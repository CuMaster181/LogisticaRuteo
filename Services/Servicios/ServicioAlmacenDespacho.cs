using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.DataStructures.NoLineales;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Services.Comparadores;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Servicio de aplicación que coordina el Buffer de Recepción, la Cola de Prioridad (Binary Heap),
/// la asignación de carga en flota vehicular y la Pila de Auditoría con reversión transaccional (Rollback).
/// Expone las operaciones de bajo nivel que usa <see cref="ServicioDespachoRuta"/> para la carga consolidada.
/// </summary>
public sealed class ServicioAlmacenDespacho
{
    private readonly BufferRecepcionPropio<Pedido> _bufferRecepcion;
    private readonly ColaPrioridadHeap<Pedido> _colaPrioridad;
    private readonly PilaEnlazada<TrazaOperacion> _pilaAuditoria;
    private readonly ArregloDinamicoPropio<Cliente> _clientes;
    private readonly ArregloDinamicoPropio<Vehiculo> _flota;
    private readonly ArregloDinamicoPropio<Pedido> _todosLosPedidos;
    private readonly TablaHash<string, Pedido> _pedidosPorId;
    private readonly TablaHash<string, Vehiculo> _vehiculosPorId;
    private readonly ArregloDinamicoPropio<TrazaOperacion> _registrosDefinitivos;
    private int _secuenciaTraza = 1;

    /// <summary>
    /// Inicializa el servicio de almacén y despacho con capacidades configurables.
    /// </summary>
    public ServicioAlmacenDespacho(int capacidadMaximaBuffer = 50_000, int capacidadMaximaPila = 50_000)
    {
        _bufferRecepcion = new BufferRecepcionPropio<Pedido>(16, capacidadMaximaBuffer);
        _colaPrioridad = new ColaPrioridadHeap<Pedido>(ComparadoresPaquetes.CompararPrioridadDespacho, 16, 100_000);
        _pilaAuditoria = new PilaEnlazada<TrazaOperacion>(capacidadMaximaPila);
        _clientes = new ArregloDinamicoPropio<Cliente>(16);
        _flota = new ArregloDinamicoPropio<Vehiculo>(8);
        _todosLosPedidos = new ArregloDinamicoPropio<Pedido>(32);
        _pedidosPorId = new TablaHash<string, Pedido>(61);
        _vehiculosPorId = new TablaHash<string, Vehiculo>(17);
        _registrosDefinitivos = new ArregloDinamicoPropio<TrazaOperacion>(8);
    }

    /// <summary>
    /// Registra un nuevo cliente en el sistema.
    /// </summary>
    public void RegistrarCliente(Cliente cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);
        int idx = _clientes.BuscarIndice(c => string.Equals(c.Id, cliente.Id, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            throw new ElementoDuplicadoException(cliente.Id);

        _clientes.Agregar(cliente);
    }

    /// <summary>
    /// Registra una unidad vehicular en la flota disponible.
    /// </summary>
    public void RegistrarVehiculo(Vehiculo vehiculo)
    {
        ArgumentNullException.ThrowIfNull(vehiculo);
        if (_vehiculosPorId.ContieneClave(vehiculo.Id))
            throw new ElementoDuplicadoException(vehiculo.Id);

        _flota.Agregar(vehiculo);
        _vehiculosPorId.Insertar(vehiculo.Id, vehiculo);
    }

    /// <summary>
    /// Obtiene una unidad de la flota por su identificador o <c>null</c> si no existe.
    /// </summary>
    public Vehiculo? ObtenerVehiculo(string vehiculoId)
    {
        if (string.IsNullOrWhiteSpace(vehiculoId))
            return null;
        return _vehiculosPorId.IntentarBuscar(vehiculoId.Trim().ToUpperInvariant(), out Vehiculo? vehiculo, out _)
            ? vehiculo
            : null;
    }

    /// <summary>
    /// Ingresa un nuevo pedido al buffer de recepción y registra la operación en la pila de auditoría.
    /// </summary>
    public void RegistrarPedidoEnRecepcion(Pedido pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        if (_pedidosPorId.ContieneClave(pedido.Id))
            throw new ElementoDuplicadoException(pedido.Id);

        pedido.Estado = EstadoPedido.EnRecepcion;
        _bufferRecepcion.Agregar(pedido);
        _todosLosPedidos.Agregar(pedido);
        _pedidosPorId.Insertar(pedido.Id, pedido);

        ApilarTraza(
            TipoOperacionTraza.RegistroPedido,
            pedido,
            EstadoPedido.EnRecepcion,
            EstadoPedido.EnRecepcion,
            null,
            null,
            $"Pedido {pedido.Id} (Guía {pedido.Paquete.NumeroGuia}, {pedido.Paquete.Servicio}) ingresado al Buffer en {pedido.NodoOrigenId}.");
    }

    /// <summary>
    /// Extrae el siguiente pedido FIFO del buffer de recepción y lo encola en la Cola de Prioridad.
    /// </summary>
    public Pedido EncolarSiguienteDesdeBuffer()
    {
        Pedido pedido = _bufferRecepcion.ExtraerPrimero();
        EstadoPedido anterior = pedido.Estado;
        pedido.Estado = EstadoPedido.EnColaDespacho;
        _colaPrioridad.Encolar(pedido);

        ApilarTraza(
            TipoOperacionTraza.EncoladoDespacho,
            pedido,
            anterior,
            EstadoPedido.EnColaDespacho,
            null,
            null,
            $"Pedido {pedido.Id} ({pedido.Paquete.Servicio}, U:{pedido.Paquete.NivelUrgencia}) clasificado en Cola de Prioridad.");

        return pedido;
    }

    /// <summary>
    /// Transfiere todos los pedidos pendientes en el buffer de recepción hacia la cola de prioridad.
    /// </summary>
    public int EncolarTodosDesdeBuffer()
    {
        int procesados = 0;
        while (_bufferRecepcion.Cantidad > 0)
        {
            EncolarSiguienteDesdeBuffer();
            procesados++;
        }
        return procesados;
    }

    /// <summary>
    /// Entrega, desde un camión, los paquetes a bordo cuyo destino es una de las paradas indicadas.
    /// Los demás paquetes permanecen en el camión. Cada entrega queda registrada en la pila de auditoría.
    /// </summary>
    public Pedido[] EntregarPaquetesEnParadas(string vehiculoId, string[] paradasIds)
    {
        Vehiculo vehiculo = ObtenerVehiculo(vehiculoId)
            ?? throw new ElementoNoEncontradoException(vehiculoId, $"No existe el vehículo '{vehiculoId}'.");

        Pedido[] aBordo = vehiculo.ObtenerPedidosAsignados();
        var entregados = new ArregloDinamicoPropio<Pedido>(Math.Max(1, aBordo.Length));
        for (int i = 0; i < aBordo.Length; i++)
        {
            Pedido p = aBordo[i];
            if (p.Estado != EstadoPedido.AsignadoAVehiculo || !EstaEnParadas(p.NodoDestinoId, paradasIds))
                continue;
            if (!vehiculo.RetirarPedido(p.Id))
                continue;

            p.Estado = EstadoPedido.Entregado;
            // VehiculoAsignadoId se conserva como historial: indica qué camión realizó la entrega.
            ApilarTraza(
                TipoOperacionTraza.Entrega,
                p,
                EstadoPedido.AsignadoAVehiculo,
                EstadoPedido.Entregado,
                vehiculo.Id,
                null,
                $"Guía {p.Paquete.NumeroGuia} entregada en {p.NodoDestinoId} desde {vehiculo.Id}.");
            entregados.Agregar(p);
        }
        return entregados.ObtenerCopiaArreglo();
    }

    private static bool EstaEnParadas(string nodoId, string[] paradasIds)
    {
        for (int i = 0; i < paradasIds.Length; i++)
        {
            if (string.Equals(paradasIds[i], nodoId, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Vehículos que todavía llevan paquetes pendientes por entregar.
    /// </summary>
    public Vehiculo[] ObtenerVehiculosConCarga()
    {
        var resultado = new ArregloDinamicoPropio<Vehiculo>(8);
        for (int i = 0; i < _flota.Cantidad; i++)
        {
            if (_flota[i].CantidadPedidos > 0)
                resultado.Agregar(_flota[i]);
        }
        return resultado.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Pedidos ya entregados, con el camión que realizó la entrega.
    /// </summary>
    public Pedido[] ObtenerPedidosEntregados()
    {
        var resultado = new ArregloDinamicoPropio<Pedido>(16);
        for (int i = 0; i < _todosLosPedidos.Cantidad; i++)
        {
            if (_todosLosPedidos[i].Estado == EstadoPedido.Entregado)
                resultado.Agregar(_todosLosPedidos[i]);
        }
        return resultado.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Busca un pedido que ya salió en un camión (estado AsignadoAVehiculo), por ID o por número de guía.
    /// </summary>
    public Pedido? BuscarEnCamion(string idOGuia)
    {
        if (string.IsNullOrWhiteSpace(idOGuia))
            return null;

        string buscado = idOGuia.Trim();
        Pedido[] activos = ObtenerPedidosActivos();
        for (int i = 0; i < activos.Length; i++)
        {
            Pedido p = activos[i];
            if (p.Estado == EstadoPedido.AsignadoAVehiculo
                && (string.Equals(p.Id, buscado, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(p.Paquete.NumeroGuia, buscado, StringComparison.OrdinalIgnoreCase)))
            {
                return p;
            }
        }
        return null;
    }

    /// <summary>
    /// Busca un pedido pendiente (en buffer de recepción o cola de prioridad) sin retirarlo.
    /// </summary>
    public Pedido? BuscarPendiente(string pedidoId)
    {
        if (string.IsNullOrWhiteSpace(pedidoId))
            return null;

        string id = pedidoId.Trim();
        for (int i = 0; i < _bufferRecepcion.Cantidad; i++)
        {
            Pedido candidato = _bufferRecepcion.ObtenerEn(i);
            if (string.Equals(candidato.Id, id, StringComparison.OrdinalIgnoreCase))
                return candidato;
        }

        Pedido[] cola = _colaPrioridad.ObtenerVistaOrdenada();
        for (int i = 0; i < cola.Length; i++)
        {
            if (string.Equals(cola[i].Id, id, StringComparison.OrdinalIgnoreCase))
                return cola[i];
        }
        return null;
    }

    /// <summary>
    /// Retira un pedido pendiente del buffer o de la cola de prioridad, sin registrar traza (la traza la emite el paso siguiente).
    /// </summary>
    public Pedido RetirarPendiente(string pedidoId)
    {
        string id = (pedidoId ?? string.Empty).Trim();

        for (int i = 0; i < _bufferRecepcion.Cantidad; i++)
        {
            if (string.Equals(_bufferRecepcion.ObtenerEn(i).Id, id, StringComparison.OrdinalIgnoreCase))
                return _bufferRecepcion.RemoverEn(i);
        }

        if (_colaPrioridad.EliminarSi(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase), out Pedido? eliminado)
            && eliminado is not null)
        {
            return eliminado;
        }

        throw new ElementoNoEncontradoException(id, $"El pedido '{id}' no está pendiente en el buffer ni en la cola de prioridad.");
    }

    /// <summary>
    /// Carga un pedido en un vehículo como parte de un despacho consolidado en ruta y deja traza reversible (DespachoRuta).
    /// Valida capacidad antes de mutar el estado: si el vehículo no admite el paquete, lanza
    /// <see cref="CapacidadVehiculoExcedidaException"/> sin alterar el pedido.
    /// </summary>
    public void RegistrarCargaEnRuta(Pedido pedido, Vehiculo vehiculo, string descripcion)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        ArgumentNullException.ThrowIfNull(vehiculo);

        if (!vehiculo.Disponible)
            throw new LogisticaException($"El vehículo {vehiculo.Id} no está disponible para despacho.");

        EstadoPedido anterior = pedido.Estado;
        string? vehiculoAnterior = pedido.VehiculoAsignadoId;

        vehiculo.AsignarPedido(pedido);

        pedido.Estado = EstadoPedido.AsignadoAVehiculo;
        pedido.VehiculoAsignadoId = vehiculo.Id;

        ApilarTraza(
            TipoOperacionTraza.DespachoRuta,
            pedido,
            anterior,
            EstadoPedido.AsignadoAVehiculo,
            vehiculoAnterior,
            vehiculo.Id,
            descripcion);
    }

    /// <summary>
    /// Cambia manualmente el estado de un pedido dejando traza reversible en la pila LIFO.
    /// </summary>
    public void CambiarEstadoPedido(string pedidoId, EstadoPedido nuevoEstado)
    {
        if (!_pedidosPorId.IntentarBuscar(pedidoId, out Pedido? pedido, out _) || pedido is null)
            throw new ElementoNoEncontradoException(pedidoId);

        EstadoPedido anterior = pedido.Estado;
        pedido.Estado = nuevoEstado;

        ApilarTraza(
            TipoOperacionTraza.CambioEstado,
            pedido,
            anterior,
            nuevoEstado,
            pedido.VehiculoAsignadoId,
            pedido.VehiculoAsignadoId,
            $"Estado de pedido {pedido.Id} actualizado de {anterior} a {nuevoEstado}.");
    }

    /// <summary>
    /// Revierte la última operación reversible (LIFO). Las trazas de paquetes ya entregados no se pueden deshacer:
    /// se retiran de la pila como registro definitivo, se informa cada una y se continúa con la siguiente operación
    /// reversible. Así la pila nunca queda bloqueada en una entrega.
    /// </summary>
    public ResultadoReversion RevertirUltimaOperacion()
    {
        var advertencias = new ArregloDinamicoPropio<string>(4);
        while (true)
        {
            if (_pilaAuditoria.EstaVacia && advertencias.Cantidad > 0)
                throw new LogisticaException(
                    "No quedan operaciones reversibles. " + string.Join(" ", advertencias.ObtenerCopiaArreglo()));

            TrazaOperacion tope = _pilaAuditoria.Cima(); // lanza EstructuraVaciaException si la pila está vacía

            if (!EsDefinitiva(tope))
            {
                TrazaOperacion revertida = _pilaAuditoria.Desapilar();
                DeshacerTraza(revertida);
                return new ResultadoReversion { Revertida = revertida, Advertencias = advertencias.ObtenerCopiaArreglo() };
            }

            TrazaOperacion definitiva = _pilaAuditoria.Desapilar();
            _registrosDefinitivos.Agregar(definitiva);
            advertencias.Agregar(
                $"No es posible revertir: el paquete {NombreGuia(definitiva.PedidoId)} ya fue entregado. Se conserva como registro definitivo.");
        }
    }

    /// <summary>
    /// Registros de operaciones de paquetes entregados que ya no se pueden revertir.
    /// </summary>
    public TrazaOperacion[] ObtenerRegistrosDefinitivos() => _registrosDefinitivos.ObtenerCopiaArreglo();

    private bool EsDefinitiva(TrazaOperacion traza) =>
        _pedidosPorId.IntentarBuscar(traza.PedidoId, out Pedido? pedido, out _)
        && pedido is not null
        && pedido.Estado == EstadoPedido.Entregado;

    private string NombreGuia(string pedidoId) =>
        _pedidosPorId.IntentarBuscar(pedidoId, out Pedido? pedido, out _) && pedido is not null
            ? pedido.Paquete.NumeroGuia
            : pedidoId;

    private void DeshacerTraza(TrazaOperacion traza)
    {
        if (!_pedidosPorId.IntentarBuscar(traza.PedidoId, out Pedido? pedido, out _) || pedido is null)
            return;

        switch (traza.TipoOperacion)
        {
            case TipoOperacionTraza.AsignacionVehiculo:
            case TipoOperacionTraza.DespachoRuta:
                if (!string.IsNullOrWhiteSpace(traza.VehiculoNuevoId)
                    && _vehiculosPorId.IntentarBuscar(traza.VehiculoNuevoId, out Vehiculo? vehiculo, out _)
                    && vehiculo is not null)
                {
                    vehiculo.RetirarPedido(pedido.Id);
                }
                pedido.VehiculoAsignadoId = traza.VehiculoAnteriorId;
                pedido.Estado = traza.EstadoAnterior;
                ReinsertarPendiente(pedido, traza.EstadoAnterior);
                break;

            case TipoOperacionTraza.EncoladoDespacho:
                _colaPrioridad.EliminarSi(p => string.Equals(p.Id, pedido.Id, StringComparison.OrdinalIgnoreCase), out _);
                pedido.Estado = traza.EstadoAnterior;
                _bufferRecepcion.Agregar(pedido);
                break;

            case TipoOperacionTraza.RegistroPedido:
                RemoverDeBufferPorId(pedido.Id);
                RemoverDeTodosLosPedidosPorId(pedido.Id);
                _pedidosPorId.Eliminar(pedido.Id);
                pedido.Estado = EstadoPedido.Cancelado;
                break;

            case TipoOperacionTraza.CambioEstado:
                pedido.Estado = traza.EstadoAnterior;
                pedido.VehiculoAsignadoId = traza.VehiculoAnteriorId;
                break;
        }

        return;
    }

    /// <summary>
    /// Obtiene todos los clientes registrados.
    /// </summary>
    public Cliente[] ObtenerClientes() => _clientes.ObtenerCopiaArreglo();

    /// <summary>
    /// Obtiene solo las unidades que pertenecen a un almacén (cada almacén tiene su propia flota independiente).
    /// </summary>
    public Vehiculo[] ObtenerFlotaPorAlmacen(string almacenId)
    {
        var resultado = new ArregloDinamicoPropio<Vehiculo>(8);
        for (int i = 0; i < _flota.Cantidad; i++)
        {
            if (string.Equals(_flota[i].AlmacenId, almacenId, StringComparison.OrdinalIgnoreCase))
                resultado.Agregar(_flota[i]);
        }
        return resultado.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Obtiene todas las unidades de la flota vehicular.
    /// </summary>
    public Vehiculo[] ObtenerFlota() => _flota.ObtenerCopiaArreglo();

    /// <summary>
    /// Obtiene los pedidos actualmente en el buffer de recepción.
    /// </summary>
    public Pedido[] ObtenerBufferRecepcion() => _bufferRecepcion.ObtenerTodos();

    /// <summary>
    /// Obtiene estadísticas de uso y memoria del buffer de recepción.
    /// </summary>
    public EstadisticasBuffer ObtenerEstadisticasBuffer() => _bufferRecepcion.ObtenerEstadisticas();

    /// <summary>
    /// Obtiene una instantánea ordenada por prioridad de los pedidos en la cola sin modificarla.
    /// </summary>
    public Pedido[] ObtenerColaPrioridadOrdenada() => _colaPrioridad.ObtenerVistaOrdenada();

    /// <summary>
    /// Obtiene todos los pedidos pendientes de salir del almacén: buffer de recepción más cola de prioridad.
    /// </summary>
    public Pedido[] ObtenerPendientes()
    {
        Pedido[] buffer = _bufferRecepcion.ObtenerTodos();
        Pedido[] cola = _colaPrioridad.ObtenerVistaOrdenada();
        var resultado = new ArregloDinamicoPropio<Pedido>(buffer.Length + cola.Length + 4);
        for (int i = 0; i < buffer.Length; i++)
            resultado.Agregar(buffer[i]);
        for (int i = 0; i < cola.Length; i++)
            resultado.Agregar(cola[i]);
        return resultado.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Obtiene los pedidos activos del sistema (no entregados ni cancelados), sin importar su ubicación.
    /// </summary>
    public Pedido[] ObtenerPedidosActivos()
    {
        var resultado = new ArregloDinamicoPropio<Pedido>(32);
        for (int i = 0; i < _todosLosPedidos.Cantidad; i++)
        {
            if (_todosLosPedidos[i].EstaActivo)
                resultado.Agregar(_todosLosPedidos[i]);
        }
        return resultado.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Obtiene el historial transaccional de la pila desde el tope (operación más reciente) hasta la base.
    /// </summary>
    public TrazaOperacion[] ObtenerTrazaAuditoria() => _pilaAuditoria.ObtenerElementos();

    /// <summary>
    /// Obtiene todos los pedidos registrados en el sistema.
    /// </summary>
    public Pedido[] ObtenerTodosLosPedidos() => _todosLosPedidos.ObtenerCopiaArreglo();

    /// <summary>
    /// Cantidad de operaciones disponibles para revertir en la pila.
    /// </summary>
    public int CantidadOperacionesReversibles => _pilaAuditoria.Cantidad;

    private void ReinsertarPendiente(Pedido pedido, EstadoPedido estadoRestaurado)
    {
        if (estadoRestaurado == EstadoPedido.EnRecepcion)
            _bufferRecepcion.Agregar(pedido);
        else
            _colaPrioridad.Encolar(pedido);
    }

    private void ApilarTraza(
        TipoOperacionTraza tipo,
        Pedido pedido,
        EstadoPedido anterior,
        EstadoPedido nuevo,
        string? vehiculoAnterior,
        string? vehiculoNuevo,
        string descripcion)
    {
        var traza = new TrazaOperacion(
            $"TRZ-{_secuenciaTraza++:D5}",
            tipo,
            pedido.Id,
            pedido.Paquete.NumeroGuia,
            anterior,
            nuevo,
            vehiculoAnterior,
            vehiculoNuevo,
            descripcion);

        _pilaAuditoria.Apilar(traza);
    }

    private void RemoverDeBufferPorId(string pedidoId)
    {
        for (int i = 0; i < _bufferRecepcion.Cantidad; i++)
        {
            if (string.Equals(_bufferRecepcion.ObtenerEn(i).Id, pedidoId, StringComparison.OrdinalIgnoreCase))
            {
                _bufferRecepcion.RemoverEn(i);
                return;
            }
        }
    }

    private void RemoverDeTodosLosPedidosPorId(string pedidoId)
    {
        int idx = _todosLosPedidos.BuscarIndice(p => string.Equals(p.Id, pedidoId, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            _todosLosPedidos.RemoverEn(idx);
    }
}
