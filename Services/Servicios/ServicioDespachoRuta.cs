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

        Pedido pedido = _almacen.BuscarPendiente(pedidoId)
            ?? throw new ElementoNoEncontradoException(pedidoId, $"El pedido '{pedidoId}' no está pendiente de despacho.");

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
