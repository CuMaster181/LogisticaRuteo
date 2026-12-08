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
            $"Pedido {pedido.Id} (Guía {pedido.Paquete.NumeroGuia}, {pedido.Paquete.Servicio}) ingresado al Buffer.");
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
    /// Toma el pedido de máxima prioridad de la cola y lo asigna al vehículo especificado,
    /// validando su capacidad máxima de peso y volumen. Si excede capacidad, el pedido permanece en cola.
    /// </summary>
    public Pedido DespacharSiguienteAVehiculo(string vehiculoId)
    {
        if (string.IsNullOrWhiteSpace(vehiculoId))
            throw new ArgumentException("Debe seleccionar un vehículo válido.", nameof(vehiculoId));

        if (!_vehiculosPorId.IntentarBuscar(vehiculoId.Trim().ToUpperInvariant(), out Vehiculo? vehiculo, out _) || vehiculo is null)
            throw new ElementoNoEncontradoException(vehiculoId, $"No existe el vehículo '{vehiculoId}'.");

        if (_colaPrioridad.EstaVacia)
            throw new EstructuraVaciaException(nameof(ColaPrioridadHeap<Pedido>), "No hay pedidos pendientes en la cola de prioridad para despachar.");

        // Inspeccionamos la cima primero para no perder el pedido si el vehículo excede su capacidad
        Pedido prioritario = _colaPrioridad.Cima();
        vehiculo.AsignarPedido(prioritario);

        // Si la asignación física tuvo éxito, desencolamos definitivamente
        _colaPrioridad.Desencolar();
        EstadoPedido estadoAnterior = prioritario.Estado;
        string? vehiculoAnterior = prioritario.VehiculoAsignadoId;

        prioritario.Estado = EstadoPedido.AsignadoAVehiculo;
        prioritario.VehiculoAsignadoId = vehiculo.Id;

        ApilarTraza(
            TipoOperacionTraza.AsignacionVehiculo,
            prioritario,
            estadoAnterior,
            EstadoPedido.AsignadoAVehiculo,
            vehiculoAnterior,
            vehiculo.Id,
            $"Guía {prioritario.Paquete.NumeroGuia} ({prioritario.Paquete.Servicio}, {prioritario.Paquete.PesoKg:F2} kg) asignada al vehículo {vehiculo.Id}.");

        return prioritario;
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
    /// Revierte la última operación registrada desapilando de la <see cref="PilaEnlazada{T}"/> (Undo / Rollback).
    /// Lanza <see cref="EstructuraVaciaException"/> si no hay operaciones que revertir.
    /// </summary>
    public TrazaOperacion RevertirUltimaOperacion()
    {
        TrazaOperacion traza = _pilaAuditoria.Desapilar();

        if (!_pedidosPorId.IntentarBuscar(traza.PedidoId, out Pedido? pedido, out _) || pedido is null)
            return traza;

        switch (traza.TipoOperacion)
        {
            case TipoOperacionTraza.AsignacionVehiculo:
                if (!string.IsNullOrWhiteSpace(traza.VehiculoNuevoId)
                    && _vehiculosPorId.IntentarBuscar(traza.VehiculoNuevoId, out Vehiculo? vehiculo, out _)
                    && vehiculo is not null)
                {
                    vehiculo.RetirarPedido(pedido.Id);
                }
                pedido.VehiculoAsignadoId = traza.VehiculoAnteriorId;
                pedido.Estado = traza.EstadoAnterior;
                _colaPrioridad.Encolar(pedido);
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
            case TipoOperacionTraza.DespachoRuta:
                pedido.Estado = traza.EstadoAnterior;
                pedido.VehiculoAsignadoId = traza.VehiculoAnteriorId;
                break;
        }

        return traza;
    }

    /// <summary>
    /// Obtiene todos los clientes registrados.
    /// </summary>
    public Cliente[] ObtenerClientes() => _clientes.ObtenerCopiaArreglo();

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
    /// Obtiene el historial transaccional de la pila desde el tope (operación más reciente) hasta la base.
    /// </summary>
    public TrazaOperacion[] ObtenerTrazaAuditoria() => _pilaAuditoria.ObtenerElementos();

    /// <summary>
    /// Obtiene todos los pedidos activos registrados en el sistema.
    /// </summary>
    public Pedido[] ObtenerTodosLosPedidos() => _todosLosPedidos.ObtenerCopiaArreglo();

    /// <summary>
    /// Cantidad de operaciones disponibles para revertir en la pila.
    /// </summary>
    public int CantidadOperacionesReversibles => _pilaAuditoria.Cantidad;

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
