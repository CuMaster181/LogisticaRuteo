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
