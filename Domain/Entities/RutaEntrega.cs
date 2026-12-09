namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Registro de una iteración del algoritmo de Dijkstra para inspección tabular paso a paso.
/// </summary>
public sealed class PasoDijkstra
{
    /// <summary>
    /// Número secuencial de iteración del algoritmo.
    /// </summary>
    public int Iteracion { get; }

    /// <summary>
    /// Identificador del nodo extraído de la cola de prioridad en esta iteración.
    /// </summary>
    public string NodoActualId { get; }

    /// <summary>
    /// Nombre del nodo actual.
    /// </summary>
    public string NodoActualNombre { get; }

    /// <summary>
    /// Distancia mínima acumulada hasta el nodo actual.
    /// </summary>
    public double DistanciaAcumulada { get; }

    /// <summary>
    /// Resumen textual de los nodos ya cerrados/visitados.
    /// </summary>
    public string NodosVisitadosResumen { get; }

    /// <summary>
    /// Resumen textual de las distancias tentativas actualizadas en la iteración.
    /// </summary>
    public string DistanciasResumen { get; }

    /// <summary>
    /// Inicializa una nueva fila de traza de Dijkstra.
    /// </summary>
    public PasoDijkstra(
        int iteracion,
        string nodoActualId,
        string nodoActualNombre,
        double distanciaAcumulada,
        string nodosVisitadosResumen,
        string distanciasResumen)
    {
        Iteracion = iteracion;
        NodoActualId = nodoActualId;
        NodoActualNombre = nodoActualNombre;
        DistanciaAcumulada = distanciaAcumulada;
        NodosVisitadosResumen = nodosVisitadosResumen;
        DistanciasResumen = distanciasResumen;
    }
}

/// <summary>
/// Resultado completo del cálculo de ruta óptima entre dos nodos mediante Dijkstra y reconstrucción recursiva.
/// </summary>
public sealed class RutaEntrega
{
    /// <summary>
    /// Identificador del nodo origen.
    /// </summary>
    public string OrigenId { get; }

    /// <summary>
    /// Identificador del nodo destino.
    /// </summary>
    public string DestinoId { get; }

    /// <summary>
    /// Indica si existe conectividad entre origen y destino.
    /// </summary>
    public bool ExisteRuta { get; }

    /// <summary>
    /// Distancia total acumulada en kilómetros (Infinito si no existe ruta).
    /// </summary>
    public double DistanciaTotalKm { get; }

    /// <summary>
    /// Tiempo total estimado en minutos.
    /// </summary>
    public double TiempoTotalMin { get; }

    /// <summary>
    /// Costo operativo total estimado en MXN.
    /// </summary>
    public double CostoTotalMxn { get; }

    /// <summary>
    /// Secuencia ordenada de nodos que conforman el camino mínimo reconstruido recursivamente.
    /// </summary>
    public NodoDistribucion[] SecuenciaNodos { get; }

    /// <summary>
    /// Secuencia de aristas viales recorridas a lo largo de la ruta óptima.
    /// </summary>
    public AristaVial[] SecuenciaAristas { get; }

    /// <summary>
    /// Traza detallada paso a paso de la ejecución de Dijkstra.
    /// </summary>
    public PasoDijkstra[] PasosDijkstra { get; }

    /// <summary>
    /// Documento textual de Hoja de Ruta para el transportista.
    /// </summary>
    public string HojaDeRutaTexto { get; }

    /// <summary>
    /// Mensaje de estado o diagnóstico (especialmente útil para grafos no conexos).
    /// </summary>
    public string Mensaje { get; }

    /// <summary>
    /// Inicializa un resultado de ruta calculada.
    /// </summary>
    public RutaEntrega(
        string origenId,
        string destinoId,
        bool existeRuta,
        double distanciaTotalKm,
        double tiempoTotalMin,
        double costoTotalMxn,
        NodoDistribucion[] secuenciaNodos,
        AristaVial[] secuenciaAristas,
        PasoDijkstra[] pasosDijkstra,
        string hojaDeRutaTexto,
        string mensaje)
    {
        OrigenId = origenId;
        DestinoId = destinoId;
        ExisteRuta = existeRuta;
        DistanciaTotalKm = distanciaTotalKm;
        TiempoTotalMin = tiempoTotalMin;
        CostoTotalMxn = costoTotalMxn;
        SecuenciaNodos = secuenciaNodos;
        SecuenciaAristas = secuenciaAristas;
        PasosDijkstra = pasosDijkstra;
        HojaDeRutaTexto = hojaDeRutaTexto;
        Mensaje = mensaje;
    }
}

/// <summary>
/// Resultado completo de un despacho consolidado en ruta desde el almacén físico donde reside el paquete.
/// </summary>
public sealed class ResultadoDespachoConsolidado
{
    /// <summary>
    /// Ruta óptima calculada por Dijkstra desde el almacén de origen hasta el destino.
    /// </summary>
    public RutaEntrega Ruta { get; init; } = null!;

    /// <summary>
    /// Vehículo asignado al recorrido consolidado.
    /// </summary>
    public Vehiculo Vehiculo { get; init; } = null!;

    /// <summary>
    /// Pedido principal que detonó la planeación de ruta.
    /// </summary>
    public Pedido PedidoPrincipal { get; init; } = null!;

    /// <summary>
    /// Todos los pedidos cargados al camión (principal + consolidados en paradas de la ruta desde el mismo almacén).
    /// </summary>
    public Pedido[] PedidosCargados { get; init; } = [];

    /// <summary>
    /// Pedidos con destino sobre la ruta que NO fueron subidos por residir en otro almacén distinto.
    /// </summary>
    public Pedido[] PedidosOmitidosOtroAlmacen { get; init; } = [];

    /// <summary>
    /// Pedidos del mismo almacén sobre la ruta que no cupieron por capacidad máxima del vehículo.
    /// </summary>
    public Pedido[] PedidosOmitidosCapacidad { get; init; } = [];

    /// <summary>
    /// Indica si el sistema corrigió o advirtió por selección de un almacén diferente al de residencia física.
    /// </summary>
    public bool AlmacenRedirigido { get; init; }

    /// <summary>
    /// Almacén físico real desde el cual partió el recorrido.
    /// </summary>
    public string AlmacenRealId { get; init; } = string.Empty;

    /// <summary>
    /// Hoja de ruta detallada con entregas parada por parada y carga total consolidada.
    /// </summary>
    public string HojaDeRutaConsolidada { get; init; } = string.Empty;

    /// <summary>
    /// Peso total en kilogramos del camión tras la consolidación.
    /// </summary>
    public double CargaTotalKg { get; init; }

    /// <summary>
    /// Volumen total en metros cúbicos del camión tras la consolidación.
    /// </summary>
    public double CargaTotalM3 { get; init; }
}
