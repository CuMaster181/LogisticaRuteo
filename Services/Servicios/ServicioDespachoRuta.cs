using System.Text;
using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Services.Comparadores;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Orquesta el despacho consolidado en ruta. Reglas aplicadas:
/// 1) Un paquete solo puede salir desde el almacén donde físicamente reside; si el usuario selecciona otro,
///    se rechaza (o se redirige automáticamente al almacén correcto).
/// 2) Dijkstra inicia obligatoriamente en ese almacén y calcula la ruta hacia el destino del paquete.
/// 3) El camión sube además los pendientes del MISMO almacén cuyo destino sea cualquier nodo de la ruta,
///    ordenados con la Cola de Prioridad y respetando peso y volumen. Los de otro almacén NO se suben.
/// </summary>
public sealed class ServicioDespachoRuta
{
    private readonly ServicioAlmacenDespacho _almacen;
    private readonly ServicioRuteoLogistico _ruteo;

    /// <summary>
    /// Inicializa el orquestador con el almacén/despacho y la red de ruteo compartidos.
    /// </summary>
    public ServicioDespachoRuta(ServicioAlmacenDespacho almacen, ServicioRuteoLogistico ruteo)
    {
        _almacen = almacen ?? throw new ArgumentNullException(nameof(almacen));
        _ruteo = ruteo ?? throw new ArgumentNullException(nameof(ruteo));
    }

    /// <summary>
    /// Ejecuta el despacho consolidado de un pedido pendiente.
    /// </summary>
    /// <param name="pedidoId">Pedido pendiente (buffer o cola) que detona la ruta.</param>
    /// <param name="almacenSeleccionadoId">Almacén que el usuario eligió como punto de salida.</param>
    /// <param name="vehiculoId">Unidad de la flota que realizará el recorrido.</param>
    /// <param name="redirigirAlAlmacenCorrecto">
    /// Si es verdadero, un almacén incorrecto se corrige automáticamente (marcando <see cref="ResultadoDespachoConsolidado.AlmacenRedirigido"/>).
    /// Si es falso, se lanza <see cref="AlmacenOrigenInvalidoException"/>.
    /// </param>
    public ResultadoDespachoConsolidado DespacharConRuta(
        string pedidoId,
        string almacenSeleccionadoId,
        string vehiculoId,
        bool redirigirAlAlmacenCorrecto = true)
    {
        if (string.IsNullOrWhiteSpace(pedidoId))
            throw new ArgumentException("Debe seleccionar un pedido pendiente.", nameof(pedidoId));
        if (string.IsNullOrWhiteSpace(almacenSeleccionadoId))
            throw new ArgumentException("Debe seleccionar el almacén de salida.", nameof(almacenSeleccionadoId));

        Pedido pedido = _almacen.BuscarPendiente(pedidoId) ?? PedidoNoPendiente(pedidoId);

        // --- Regla 1: validación estricta del almacén de origen ---
        string almacenReal = pedido.NodoOrigenId;
        NodoDistribucion nodoAlmacen = _ruteo.ObtenerNodo(almacenReal)
            ?? throw new ElementoNoEncontradoException(almacenReal, $"El almacén '{almacenReal}' donde reside el paquete no existe en la red.");
        if (nodoAlmacen.Tipo != TipoNodo.Almacen)
            throw new LogisticaException($"El nodo '{almacenReal}' no es un Almacén; no puede originar despachos.");

        string almacenSel = almacenSeleccionadoId.Trim().ToUpperInvariant();
        bool redirigido = false;
        if (!string.Equals(almacenSel, almacenReal, StringComparison.OrdinalIgnoreCase))
        {
            if (!redirigirAlAlmacenCorrecto)
                throw new AlmacenOrigenInvalidoException(pedido.Paquete.NumeroGuia, almacenSel, almacenReal);
            redirigido = true;
        }

        Vehiculo vehiculo = _almacen.ObtenerVehiculo(vehiculoId)
            ?? throw new ElementoNoEncontradoException(vehiculoId, $"No existe el vehículo '{vehiculoId}'.");
        if (!vehiculo.Disponible)
            throw new LogisticaException($"El vehículo {vehiculo.Id} no está disponible para despacho.");
        if (!string.Equals(vehiculo.AlmacenId, almacenReal, StringComparison.OrdinalIgnoreCase))
            throw new LogisticaException(
                $"El vehículo {vehiculo.Id} pertenece a {vehiculo.AlmacenId}. El paquete sale desde {almacenReal}: seleccione una unidad de ese almacén.");

        // --- Regla 2: Dijkstra desde el almacén real ---
        string destinoId = pedido.NodoDestinoId;
        if (_ruteo.ObtenerNodo(destinoId) is null)
            throw new ElementoNoEncontradoException(destinoId, $"El destino '{destinoId}' del pedido no existe en la red.");

        RutaEntrega ruta = _ruteo.CalcularRutaOptima(almacenReal, destinoId);
        if (!ruta.ExisteRuta)
            throw new RutaNoEncontradaException(almacenReal, destinoId);

        if (!vehiculo.PuedeCargar(pedido.Paquete))
        {
            throw new CapacidadVehiculoExcedidaException(
                vehiculo.Id,
                $"El paquete '{pedido.Paquete.NumeroGuia}' ({pedido.Paquete.PesoKg:F2} kg / {pedido.Paquete.VolumenM3:F3} m³) " +
                $"excede la capacidad disponible de {vehiculo.Id} ({vehiculo.CapacidadMaximaKg - vehiculo.CargaActualKg:F2} kg libres).");
        }

        // --- Carga del paquete principal ---
        var cargados = new ArregloDinamicoPropio<Pedido>(8);
        _almacen.RetirarPendiente(pedido.Id);
        _almacen.RegistrarCargaEnRuta(
            pedido,
            vehiculo,
            $"Despacho consolidado {almacenReal} -> {destinoId} (paquete principal).");
        cargados.Agregar(pedido);

        // --- Regla 3: consolidación de carga por la ruta ---
        NodoDistribucion[] nodosRuta = ruta.SecuenciaNodos;
        Pedido[] pendientes = _almacen.ObtenerPendientes();

        var mismoAlmacen = new ColaPrioridadHeap<Pedido>(ComparadoresPaquetes.CompararPrioridadDespacho, 16, 100_000);
        var otroAlmacen = new ArregloDinamicoPropio<Pedido>(8);

        for (int i = 0; i < pendientes.Length; i++)
        {
            Pedido candidato = pendientes[i];
            if (string.Equals(candidato.Id, pedido.Id, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!EsParadaDeRuta(candidato.NodoDestinoId, nodosRuta))
                continue;

            if (string.Equals(candidato.NodoOrigenId, almacenReal, StringComparison.OrdinalIgnoreCase))
                mismoAlmacen.Encolar(candidato);
            else
                otroAlmacen.Agregar(candidato); // Se omite: reside en otro almacén
        }

        var omitidosCapacidad = new ArregloDinamicoPropio<Pedido>(8);
        while (!mismoAlmacen.EstaVacia)
        {
            Pedido candidato = mismoAlmacen.Desencolar();
            if (!vehiculo.PuedeCargar(candidato.Paquete))
            {
                omitidosCapacidad.Agregar(candidato);
                continue;
            }

            _almacen.RetirarPendiente(candidato.Id);
            _almacen.RegistrarCargaEnRuta(
                candidato,
                vehiculo,
                $"Consolidado en ruta {almacenReal} -> {candidato.NodoDestinoId} (acompaña a {pedido.Id}).");
            cargados.Agregar(candidato);
        }

        Pedido[] arrCargados = cargados.ObtenerCopiaArreglo();
        Pedido[] arrOtroAlmacen = otroAlmacen.ObtenerCopiaArreglo();
        Pedido[] arrCapacidad = omitidosCapacidad.ObtenerCopiaArreglo();

        string hoja = GenerarHojaConsolidada(
            ruta, vehiculo, pedido, almacenSel, almacenReal, redirigido,
            arrCargados, arrOtroAlmacen, arrCapacidad);

        return new ResultadoDespachoConsolidado
        {
            Ruta = ruta,
            Vehiculo = vehiculo,
            PedidoPrincipal = pedido,
            PedidosCargados = arrCargados,
            PedidosOmitidosOtroAlmacen = arrOtroAlmacen,
            PedidosOmitidosCapacidad = arrCapacidad,
            AlmacenRedirigido = redirigido,
            AlmacenRealId = almacenReal,
            HojaDeRutaConsolidada = hoja,
            CargaTotalKg = vehiculo.CargaActualKg,
            CargaTotalM3 = vehiculo.VolumenActualM3
        };
    }

    /// <summary>
    /// Valida la selección de origen y destino antes del diagnóstico de ruta. Solo se cancela si no existe
    /// ningún paquete activo con ese destino (ni en almacén ni en camión) o si todos ya fueron entregados.
    /// Si el paquete existe en cualquier ubicación, la ruta se calcula como diagnóstico.
    /// </summary>
    /// <exception cref="SeleccionRutaInvalidaException">Con un mensaje listo para mostrar al usuario.</exception>
    public void ValidarSeleccionRuta(string origenId, string destinoId)
    {
        if (string.IsNullOrWhiteSpace(origenId) || string.IsNullOrWhiteSpace(destinoId))
            throw new SeleccionRutaInvalidaException("Seleccione el almacén de origen y el punto de destino.");

        string origen = origenId.Trim().ToUpperInvariant();
        string destino = destinoId.Trim().ToUpperInvariant();

        NodoDistribucion nodoOrigen = _ruteo.ObtenerNodo(origen)
            ?? throw new SeleccionRutaInvalidaException($"El origen '{origen}' no existe en la red.");
        if (nodoOrigen.Tipo != TipoNodo.Almacen)
            throw new SeleccionRutaInvalidaException($"'{origen}' no es un almacén; solo un almacén puede originar una ruta.");
        if (_ruteo.ObtenerNodo(destino) is null)
            throw new SeleccionRutaInvalidaException($"El destino '{destino}' no existe en la red.");

        if (PaquetesHacia(destino).Length > 0)
            return;

        if (HayEntregadosHacia(destino))
            throw new SeleccionRutaInvalidaException(
                $"Los paquetes con destino a {destino} ya fueron entregados. No se puede generar la ruta.");

        throw new SeleccionRutaInvalidaException(
            $"No hay paquetes con destino a {destino}. No se puede generar la ruta.");
    }

    /// <summary>
    /// Describe, para cada paquete activo con destino dado, dónde está: dentro de un camión (y de qué almacén)
    /// o dentro de un almacén. Sirve como diagnóstico junto a la ruta calculada.
    /// </summary>
    public string DescribirPaquetesRuta(string origenId, string destinoId)
    {
        string origen = origenId.Trim().ToUpperInvariant();
        string destino = destinoId.Trim().ToUpperInvariant();
        Pedido[] hacia = PaquetesHacia(destino);
        if (hacia.Length == 0)
            return $"No hay paquetes activos con destino a {destino}.";

        var sb = new StringBuilder();
        for (int i = 0; i < hacia.Length; i++)
        {
            Pedido p = hacia[i];
            string guia = p.Paquete.NumeroGuia;
            if (p.Estado == EstadoPedido.AsignadoAVehiculo)
            {
                Vehiculo? camion = _almacen.ObtenerVehiculo(p.VehiculoAsignadoId ?? string.Empty);
                string almacenCamion = camion?.AlmacenId ?? "desconocido";
                if (string.Equals(almacenCamion, origen, StringComparison.OrdinalIgnoreCase))
                    sb.AppendLine($"• {guia}: va en el camión {p.VehiculoAsignadoId} de {origen}. Se entrega si su parada está en la ruta.");
                else
                    sb.AppendLine($"• {guia}: va en el camión {p.VehiculoAsignadoId} de {almacenCamion}; no puede entregarse desde {origen}.");
            }
            else if (string.Equals(p.NodoOrigenId, origen, StringComparison.OrdinalIgnoreCase))
            {
                sb.AppendLine($"• {guia}: está dentro de {NombreNodo(origen)}. Debe subir a un camión de ese almacén.");
            }
            else
            {
                sb.AppendLine($"• {guia}: está dentro de {NombreNodo(p.NodoOrigenId)}. No puede salir desde {origen}.");
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Indica si el camión indicado, que pertenece al almacén de origen, lleva al menos un paquete
    /// cuya parada está en la ruta calculada.
    /// </summary>
    public bool PuedeEntregarEnRuta(string vehiculoId, string origenId, string destinoId)
    {
        Vehiculo? camion = _almacen.ObtenerVehiculo(vehiculoId);
        if (camion is null || !string.Equals(camion.AlmacenId, origenId.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;

        RutaEntrega ruta = _ruteo.CalcularRutaOptima(origenId.Trim().ToUpperInvariant(), destinoId.Trim().ToUpperInvariant());
        if (!ruta.ExisteRuta)
            return false;

        Pedido[] aBordo = camion.ObtenerPedidosAsignados();
        for (int i = 0; i < aBordo.Length; i++)
        {
            if (aBordo[i].Estado == EstadoPedido.AsignadoAVehiculo && EsParadaDeRuta(aBordo[i].NodoDestinoId, ruta.SecuenciaNodos))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Entrega desde el camión los paquetes cuyas paradas están en la ruta de origen a destino.
    /// Los demás paquetes del camión se quedan a bordo.
    /// </summary>
    public Pedido[] EntregarEnRuta(string vehiculoId, string origenId, string destinoId)
    {
        string origen = origenId.Trim().ToUpperInvariant();
        string destino = destinoId.Trim().ToUpperInvariant();
        Vehiculo camion = _almacen.ObtenerVehiculo(vehiculoId)
            ?? throw new ElementoNoEncontradoException(vehiculoId, $"No existe el vehículo '{vehiculoId}'.");

        if (!string.Equals(camion.AlmacenId, origen, StringComparison.OrdinalIgnoreCase))
            throw new LogisticaException(
                $"El camión {camion.Id} pertenece a {camion.AlmacenId}. Solo puede entregar paquetes de su propio almacén.");

        RutaEntrega ruta = _ruteo.CalcularRutaOptima(origen, destino);
        if (!ruta.ExisteRuta)
            throw new RutaNoEncontradaException(origen, destino);

        NodoDistribucion[] nodos = ruta.SecuenciaNodos;
        var paradas = new string[nodos.Length - 1];
        for (int i = 1; i < nodos.Length; i++)
            paradas[i - 1] = nodos[i].Id;

        Pedido[] entregados = _almacen.EntregarPaquetesEnParadas(camion.Id, paradas);
        if (entregados.Length == 0)
            throw new LogisticaException(
                $"Ningún paquete a bordo de {camion.Id} tiene su parada en la ruta {origen} -> {destino}.");
        return entregados;
    }

    private Pedido[] PaquetesHacia(string destino)
    {
        var resultado = new ArregloDinamicoPropio<Pedido>(8);
        Pedido[] activos = _almacen.ObtenerPedidosActivos();
        for (int i = 0; i < activos.Length; i++)
        {
            if (string.Equals(activos[i].NodoDestinoId, destino, StringComparison.OrdinalIgnoreCase))
                resultado.Agregar(activos[i]);
        }
        return resultado.ObtenerCopiaArreglo();
    }

    private bool HayEntregadosHacia(string destino)
    {
        Pedido[] todos = _almacen.ObtenerTodosLosPedidos();
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i].Estado == EstadoPedido.Entregado
                && string.Equals(todos[i].NodoDestinoId, destino, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private string NombreNodo(string nodoId)
    {
        NodoDistribucion? nodo = _ruteo.ObtenerNodo(nodoId);
        return nodo is null ? nodoId : $"{nodo.Id} ({nodo.Nombre})";
    }

    /// <summary>
    /// Pendientes que un camión que sale de <paramref name="almacenId"/> cargaría sobre la ruta dada:
    /// mismo almacén de origen y destino en cualquier parada de la ruta.
    /// </summary>
    public Pedido[] ObtenerPaquetesConsolidables(string almacenId, RutaEntrega ruta)
    {
        var resultado = new ArregloDinamicoPropio<Pedido>(8);
        if (!ruta.ExisteRuta)
            return resultado.ObtenerCopiaArreglo();

        NodoDistribucion[] nodos = ruta.SecuenciaNodos;
        Pedido[] pendientes = _almacen.ObtenerPendientes();
        for (int i = 0; i < pendientes.Length; i++)
        {
            Pedido p = pendientes[i];
            if (string.Equals(p.NodoOrigenId, almacenId, StringComparison.OrdinalIgnoreCase)
                && EsParadaDeRuta(p.NodoDestinoId, nodos))
            {
                resultado.Agregar(p);
            }
        }
        return resultado.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Desglosa qué paquetes se descargan en cada parada de la ruta, en el orden del recorrido.
    /// </summary>
    public EntregaParada[] ObtenerEntregasPorParada(RutaEntrega ruta, Pedido[] paquetes)
    {
        var resultado = new ArregloDinamicoPropio<EntregaParada>(8);
        if (!ruta.ExisteRuta)
            return resultado.ObtenerCopiaArreglo();

        NodoDistribucion[] nodos = ruta.SecuenciaNodos;
        for (int i = 1; i < nodos.Length; i++)
        {
            for (int j = 0; j < paquetes.Length; j++)
            {
                if (string.Equals(paquetes[j].NodoDestinoId, nodos[i].Id, StringComparison.OrdinalIgnoreCase))
                {
                    resultado.Agregar(new EntregaParada
                    {
                        IndiceParada = i,
                        Nodo = nodos[i],
                        Pedido = paquetes[j]
                    });
                }
            }
        }
        return resultado.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Mensaje para un paquete que ya va en un camión: evita volver a rutearlo o asignarlo por duplicado.
    /// </summary>
    private static string MensajeYaEnCamion(Pedido p) =>
        $"El paquete {p.Paquete.NumeroGuia} ya va en entrega en el camión {p.VehiculoAsignadoId}.";

    /// <summary>
    /// Lanza el mensaje adecuado cuando un pedido no está pendiente: si ya va en camión, lo indica.
    /// </summary>
    private Pedido PedidoNoPendiente(string pedidoId)
    {
        Pedido? enCamion = _almacen.BuscarEnCamion(pedidoId);
        if (enCamion is not null)
            throw new LogisticaException(MensajeYaEnCamion(enCamion));
        throw new ElementoNoEncontradoException(pedidoId, $"El pedido '{pedidoId}' no está pendiente de despacho.");
    }

    /// <summary>
    /// Verifica si un nodo es una parada de la ruta (se excluyen el origen y el propio almacén).
    /// </summary>
    private static bool EsParadaDeRuta(string nodoId, NodoDistribucion[] nodosRuta)
    {
        for (int i = 1; i < nodosRuta.Length; i++)
        {
            if (string.Equals(nodosRuta[i].Id, nodoId, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private string GenerarHojaConsolidada(
        RutaEntrega ruta,
        Vehiculo vehiculo,
        Pedido principal,
        string almacenSeleccionado,
        string almacenReal,
        bool redirigido,
        Pedido[] cargados,
        Pedido[] omitidosOtroAlmacen,
        Pedido[] omitidosCapacidad)
    {
        NodoDistribucion[] nodos = ruta.SecuenciaNodos;
        var sb = new StringBuilder();

        sb.AppendLine("=== HOJA DE RUTA CONSOLIDADA DEL TRANSPORTISTA ===");
        sb.AppendLine($"Vehículo          : {vehiculo.Id} ({vehiculo.Modelo}) · Placa {vehiculo.Placa}");
        sb.AppendLine($"Almacén de salida : {nodos[0].Id} - {nodos[0].Nombre}");
        if (redirigido)
        {
            sb.AppendLine($"AVISO: el almacén seleccionado ({almacenSeleccionado}) no contiene el paquete {principal.Paquete.NumeroGuia}.");
            sb.AppendLine($"       El despacho se redirigió automáticamente a su almacén real ({almacenReal}).");
        }
        sb.AppendLine($"Paquete principal : {principal.Paquete.NumeroGuia} ({principal.Id}) -> destino {principal.NodoDestinoId}");
        sb.AppendLine($"Ruta óptima       : {string.Join(" -> ", NombresIds(nodos))}");
        sb.AppendLine($"Distancia {ruta.DistanciaTotalKm:F2} km | Tiempo {ruta.TiempoTotalMin:F1} min | Costo ${ruta.CostoTotalMxn:F2} MXN");
        sb.AppendLine("------------------------------------------------------------");

        sb.AppendLine($"PARADA 0 · ORIGEN  {nodos[0].Id} ({nodos[0].Tipo.Etiqueta()}): carga inicial de {cargados.Length} paquete(s).");
        for (int i = 1; i < nodos.Length; i++)
        {
            NodoDistribucion parada = nodos[i];
            bool esFinal = i == nodos.Length - 1;
            sb.AppendLine($"PARADA {i} · {parada.Id} - {parada.Nombre} [{parada.Tipo.Etiqueta()}]{(esFinal ? "  (DESTINO FINAL)" : string.Empty)}");

            int entregas = 0;
            for (int j = 0; j < cargados.Length; j++)
            {
                Pedido p = cargados[j];
                if (!string.Equals(p.NodoDestinoId, parada.Id, StringComparison.OrdinalIgnoreCase))
                    continue;
                entregas++;
                sb.AppendLine($"     ↓ Entregar {p.Paquete.NumeroGuia} ({p.Id}) · {p.Paquete.PesoKg:F2} kg · {p.Paquete.Servicio}");
            }
            if (entregas == 0)
                sb.AppendLine("     (sin entregas en esta parada: paso de tránsito)");
        }

        sb.AppendLine("------------------------------------------------------------");
        double pctPeso = vehiculo.PorcentajeUsoPeso;
        sb.AppendLine($"CARGA TOTAL: {cargados.Length} paquete(s) | Peso {vehiculo.CargaActualKg:F2} / {vehiculo.CapacidadMaximaKg:F1} kg ({pctPeso:F1}%) | " +
                      $"Volumen {vehiculo.VolumenActualM3:F2} / {vehiculo.CapacidadMaximaM3:F1} m³ ({vehiculo.PorcentajeUsoVolumen:F1}%)");

        sb.AppendLine($"Omitidos por residir en OTRO almacén ({omitidosOtroAlmacen.Length}):");
        for (int i = 0; i < omitidosOtroAlmacen.Length; i++)
        {
            Pedido p = omitidosOtroAlmacen[i];
            sb.AppendLine($"   - {p.Paquete.NumeroGuia} · está en {p.NodoOrigenId} · destino {p.NodoDestinoId}");
        }
        sb.AppendLine($"Omitidos por CAPACIDAD del vehículo ({omitidosCapacidad.Length}):");
        for (int i = 0; i < omitidosCapacidad.Length; i++)
        {
            Pedido p = omitidosCapacidad[i];
            sb.AppendLine($"   - {p.Paquete.NumeroGuia} · {p.Paquete.PesoKg:F2} kg · destino {p.NodoDestinoId}");
        }

        return sb.ToString();
    }

    private static string[] NombresIds(NodoDistribucion[] nodos)
    {
        var ids = new string[nodos.Length];
        for (int i = 0; i < nodos.Length; i++)
            ids[i] = nodos[i].Id;
        return ids;
    }
}
