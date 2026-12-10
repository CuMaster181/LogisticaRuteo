namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Métrica de consumo y capacidad del buffer de recepción de memoria dinámica.
/// </summary>
public sealed class EstadisticasBuffer
{
    /// <summary>
    /// Cantidad actual de elementos almacenados.
    /// </summary>
    public int Cantidad { get; init; }

    /// <summary>
    /// Capacidad asignada actualmente en el arreglo interno.
    /// </summary>
    public int CapacidadActual { get; init; }

    /// <summary>
    /// Capacidad máxima permitida antes de lanzar desbordamiento.
    /// </summary>
    public int CapacidadMaxima { get; init; }

    /// <summary>
    /// Porcentaje de ocupación del arreglo actual.
    /// </summary>
    public double FactorUsoPorcentaje { get; init; }

    /// <summary>
    /// Memoria estimada ocupada por el buffer y sus referencias en bytes.
    /// </summary>
    public long MemoriaEstimadaBytes { get; init; }

    /// <summary>
    /// Número total de operaciones de redimensionamiento ejecutadas.
    /// </summary>
    public int TotalRedimensionamientos { get; init; }
}

/// <summary>
/// Estadísticas de dispersión de la Tabla Hash propia.
/// </summary>
public sealed class EstadisticasHash
{
    /// <summary>
    /// Cantidad total de entradas almacenadas.
    /// </summary>
    public int CantidadElementos { get; init; }

    /// <summary>
    /// Número de cubetas (buckets) del arreglo subyacente.
    /// </summary>
    public int CapacidadCubetas { get; init; }

    /// <summary>
    /// Factor de carga actual (CantidadElementos / CapacidadCubetas).
    /// </summary>
    public double FactorCarga { get; init; }

    /// <summary>
    /// Conteo acumulado de colisiones resueltas por encadenamiento.
    /// </summary>
    public long ColisionesTotales { get; init; }

    /// <summary>
    /// Longitud máxima observada en una cubeta encadenada.
    /// </summary>
    public int LongitudMaximaCubeta { get; init; }

    /// <summary>
    /// Cantidad de cubetas no vacías.
    /// </summary>
    public int CubetasOcupadas { get; init; }

    /// <summary>
    /// Cantidad de rehashings ejecutados dinámicamente.
    /// </summary>
    public int TotalRehashings { get; init; }
}

/// <summary>
/// Resultado comparativo de una búsqueda individual en Secuencial vs. ABB vs. Tabla Hash.
/// </summary>
public sealed class ResultadoBusquedaComparativa
{
    /// <summary>
    /// Número de guía consultado.
    /// </summary>
    public string NumeroGuia { get; init; } = string.Empty;

    /// <summary>
    /// Paquete encontrado, o null si no existe.
    /// </summary>
    public Paquete? PaqueteEncontrado { get; init; }

    /// <summary>
    /// Tiempo en milisegundos de la búsqueda en Tabla Hash.
    /// </summary>
    public double TiempoHashMs { get; init; }

    /// <summary>
    /// Ticks de alta resolución de la búsqueda en Tabla Hash.
    /// </summary>
    public long TicksHash { get; init; }

    /// <summary>
    /// Comparaciones realizadas en Tabla Hash.
    /// </summary>
    public int ComparacionesHash { get; init; }

    /// <summary>
    /// Tiempo en milisegundos de la búsqueda en el ABB.
    /// </summary>
    public double TiempoAbbMs { get; init; }

    /// <summary>
    /// Ticks de alta resolución de la búsqueda en el ABB.
    /// </summary>
    public long TicksAbb { get; init; }

    /// <summary>
    /// Comparaciones realizadas en el ABB.
    /// </summary>
    public int ComparacionesAbb { get; init; }

    /// <summary>
    /// Tiempo en milisegundos de la búsqueda secuencial lineal.
    /// </summary>
    public double TiempoSecuencialMs { get; init; }

    /// <summary>
    /// Ticks de alta resolución de la búsqueda secuencial.
    /// </summary>
    public long TicksSecuencial { get; init; }

    /// <summary>
    /// Comparaciones realizadas en la búsqueda secuencial.
    /// </summary>
    public int ComparacionesSecuencial { get; init; }
}

/// <summary>
/// Resultado de una corrida de banco de pruebas de ordenamiento para un tamaño N específico.
/// </summary>
public sealed class ResultadoOrdenamientoBenchmark
{
    /// <summary>
    /// Tamaño del lote evaluado (ej. 10,000, 50,000, 100,000).
    /// </summary>
    public int TamanoLote { get; init; }

    /// <summary>
    /// Nombre del algoritmo evaluado.
    /// </summary>
    public string Algoritmo { get; init; } = string.Empty;

    /// <summary>
    /// Notación asintótica teórica esperada.
    /// </summary>
    public string ComplejidadTeorica { get; init; } = string.Empty;

    /// <summary>
    /// Tiempo real de reloj en milisegundos (Stopwatch).
    /// </summary>
    public double TiempoWallMs { get; init; }

    /// <summary>
    /// Tiempo de procesador en milisegundos (TotalProcessorTime).
    /// </summary>
    public double TiempoCpuMs { get; init; }

    /// <summary>
    /// Duración exacta medida con Stopwatch en ticks (1 tick = 100 ns).
    /// </summary>
    public long TiempoTicks { get; init; }

    /// <summary>
    /// Memoria estimada del algoritmo: arreglo de trabajo más auxiliares de referencias, en bytes.
    /// </summary>
    public long MemoriaEstimadaBytes { get; init; }

    /// <summary>
    /// Conteo aproximado o medido de comparaciones ejecutadas.
    /// </summary>
    public long Comparaciones { get; init; }

    /// <summary>
    /// Valor teórico normalizado (O(n log n) o O(n²)) para graficar la curva teórica frente a la empírica.
    /// </summary>
    public double MetricaTeoricaNormalizada { get; init; }

    /// <summary>
    /// Indica si el resultado fue medido íntegramente o extrapolado en muestra controlada (para O(n²) en lotes enormes).
    /// </summary>
    public bool EsMuestraControlada { get; init; }

    /// <summary>
    /// Indica que el arreglo resultante quedó correctamente ordenado.
    /// </summary>
    public bool VerificadoOrdenado { get; init; }
}

/// <summary>
/// Resultado de una corrida comparativa de búsqueda masiva (Secuencial vs ABB vs Hash).
/// </summary>
public sealed class ResultadoBusquedaBenchmark
{
    /// <summary>
    /// Tamaño del catálogo indexado.
    /// </summary>
    public int TamanoLote { get; init; }

    /// <summary>
    /// Cantidad de consultas aleatorias ejecutadas en la prueba.
    /// </summary>
    public int ConsultasEjecutadas { get; init; }

    /// <summary>
    /// Tiempo total en ms usando Tabla Hash O(1) promedio.
    /// </summary>
    public double TiempoHashMs { get; init; }

    /// <summary>
    /// Tiempo total en ms usando Árbol Binario de Búsqueda O(log n) promedio.
    /// </summary>
    public double TiempoAbbMs { get; init; }

    /// <summary>
    /// Tiempo total en ms usando Búsqueda Secuencial O(n).
    /// </summary>
    public double TiempoSecuencialMs { get; init; }

    /// <summary>
    /// Promedio de comparaciones por consulta en Tabla Hash.
    /// </summary>
    public double PromedioComparacionesHash { get; init; }

    /// <summary>
    /// Promedio de comparaciones por consulta en ABB.
    /// </summary>
    public double PromedioComparacionesAbb { get; init; }

    /// <summary>
    /// Promedio de comparaciones por consulta en Búsqueda Secuencial.
    /// </summary>
    public double PromedioComparacionesSecuencial { get; init; }
    /// <summary>Ticks exactos de Stopwatch consumidos por las consultas con tabla hash.</summary>
    public long TicksHash { get; init; }

    /// <summary>Ticks exactos de Stopwatch consumidos por las consultas con ABB.</summary>
    public long TicksAbb { get; init; }

    /// <summary>Ticks exactos de Stopwatch consumidos por las consultas secuenciales.</summary>
    public long TicksSecuencial { get; init; }
}

/// <summary>
/// Información de progreso reportada de forma asíncrona a la interfaz WinForms.
/// </summary>
/// <summary>
/// Estados posibles de un paso del benchmark o de un caso de prueba (para actualizar la tabla fila por fila).
/// </summary>
public static class EstadoEjecucion
{
    public const string Pendiente = "Pendiente";
    public const string Ejecutando = "Ejecutando...";
    public const string Completado = "Completado";
    public const string Aprobada = "APROBADA";
    public const string Fallida = "FALLIDA";
    public const string Error = "ERROR";
    public const string Cancelado = "CANCELADO";
}

/// <summary>
/// Progreso en tiempo real del benchmark: cada paso reporta su inicio y su resultado exacto al terminar.
/// </summary>
public sealed class ProgresoBenchmark
{
    /// <summary>Porcentaje global de avance (0–100).</summary>
    public int Porcentaje { get; init; }

    /// <summary>Descripción legible de la etapa actual.</summary>
    public string Etapa { get; init; } = string.Empty;

    /// <summary>Estado del paso (<see cref="EstadoEjecucion"/>).</summary>
    public string Estado { get; init; } = EstadoEjecucion.Ejecutando;

    /// <summary>Tamaño del lote al que pertenece el paso.</summary>
    public int TamanoLote { get; init; }

    /// <summary>Nombre del algoritmo o estructura del paso.</summary>
    public string Algoritmo { get; init; } = string.Empty;

    /// <summary>Resultado de un paso de ordenamiento completado.</summary>
    public ResultadoOrdenamientoBenchmark? Ordenamiento { get; init; }

    /// <summary>Resultado de un paso de búsqueda completado.</summary>
    public ResultadoBusquedaBenchmark? Busqueda { get; init; }

    /// <summary>Vista previa de como máximo 100 registros ya ordenados.</summary>
    public Paquete[]? VistaPrevia { get; init; }

    /// <summary>Mensaje exacto de la excepción cuando el paso falla.</summary>
    public string? MensajeError { get; init; }
}

/// <summary>
/// Progreso en tiempo real de la suite de pruebas: informa el inicio y el resultado de cada caso.
/// </summary>
public sealed class ProgresoPrueba
{
    /// <summary>Posición del caso en la suite.</summary>
    public int Indice { get; init; }

    /// <summary>Identificador del caso (p. ej. L01).</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Estado del caso (<see cref="EstadoEjecucion"/>).</summary>
    public string Estado { get; init; } = EstadoEjecucion.Ejecutando;

    /// <summary>Resultado del caso cuando ya terminó; nulo mientras se ejecuta.</summary>
    public ResultadoPrueba? Resultado { get; init; }
}

public sealed class ResultadoPrueba
{
    /// <summary>
    /// Identificador secuencial de la prueba.
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Categoría técnica de la prueba (Lineales, No Lineales, Grafos, Consolidación, Integración).
    /// </summary>
    public string Categoria { get; init; } = string.Empty;

    /// <summary>
    /// Nombre descriptivo del caso de prueba.
    /// </summary>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>
    /// Indica si todas las aserciones se cumplieron satisfactoriamente.
    /// </summary>
    public bool Aprobada { get; init; }

    /// <summary>
    /// Duración de ejecución en milisegundos.
    /// </summary>
    public double TiempoMs { get; init; }

    /// <summary>
    /// Detalle de resultado o mensaje de falla capturado.
    /// </summary>
    public string Mensaje { get; init; } = string.Empty;
}
