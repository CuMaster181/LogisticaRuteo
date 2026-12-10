using System.Diagnostics;
using LogisticaRuteo.DataStructures.Busqueda;
using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.DataStructures.NoLineales;
using LogisticaRuteo.DataStructures.Ordenamiento;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Interfaces;
using LogisticaRuteo.Services.Comparadores;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Banco de pruebas empírico en tiempo real. Genera lotes aleatorios de 10,000, 50,000 y 100,000 paquetes,
/// ejecuta las estructuras y algoritmos propios y mide con <see cref="Stopwatch"/> (ms y ticks) y con el
/// tiempo de CPU del proceso. Cada paso se reporta a la interfaz al iniciar (Ejecutando...) y al terminar
/// (Completado o Error), para que la tabla se actualice fila por fila.
/// </summary>
public sealed class BenchmarkService
{
    /// <summary>Tamaños oficiales del banco de pruebas.</summary>
    public static readonly int[] TamanosOficiales = [10_000, 50_000, 100_000];

    /// <summary>Tamaño máximo que InsertionSort (O(n²)) ejecuta de forma directa; lotes mayores se proyectan.</summary>
    public const int LimiteInsertionSortDirecto = 10_000;

    /// <summary>Número máximo de registros ordenados que se muestran en la vista previa.</summary>
    public const int TamanoVistaPrevia = 100;

    private const int NumConsultas = 250;

    /// <summary>
    /// Ejecuta la batería completa de forma asíncrona. Se puede cancelar entre pasos; los errores de un paso
    /// se reportan y no detienen la batería.
    /// </summary>
    public async Task<(ResultadoOrdenamientoBenchmark[] Ordenamientos, ResultadoBusquedaBenchmark[] Busquedas)>
        EjecutarBateriaCompletaAsync(
            CriterioOrdenamiento criterio,
            IProgress<ProgresoBenchmark>? progreso = null,
            CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            var ordenamientos = new ArregloDinamicoPropio<ResultadoOrdenamientoBenchmark>(12);
            var busquedas = new ArregloDinamicoPropio<ResultadoBusquedaBenchmark>(4);

            Comparison<Paquete> comparador = ComparadoresPaquetes.ObtenerComparadorOrdenamiento(criterio);
            var quickSort = new QuickSortOrdenador<Paquete>();
            var mergeSort = new MergeSortOrdenador<Paquete>();
            var insertionSort = new InsertionSortOrdenador<Paquete>();

            int totalPasos = TamanosOficiales.Length * 4;
            int pasosTerminados = 0;
            string algoritmoActual = string.Empty;

            try
            {
                for (int t = 0; t < TamanosOficiales.Length; t++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int n = TamanosOficiales[t];

                    Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Ejecutando,
                        $"Generando lote aleatorio de {n:N0} paquetes...", n, "Generación de datos");
                    Paquete[]? lote = GeneradorDatosAleatorios.GenerarLotePaquetes(n, semilla: 2026 + n);

                    // 1. QuickSort (in-place, mediana de tres) sobre el lote completo
                    algoritmoActual = quickSort.NombreAlgoritmo;
                    cancellationToken.ThrowIfCancellationRequested();
                    Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Ejecutando,
                        $"Ejecutando {algoritmoActual} sobre {n:N0} registros...", n, algoritmoActual);
                    try
                    {
                        ResultadoOrdenamientoBenchmark r = MedirOrdenamiento(quickSort, lote!, comparador, n, out Paquete[] ordenado);
                        ordenamientos.Agregar(r);
                        pasosTerminados++;
                        Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Completado,
                            $"{algoritmoActual} sobre {n:N0} completado.", n, algoritmoActual,
                            ordenamiento: r, vistaPrevia: ObtenerVistaPrevia(ordenado));
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        pasosTerminados++;
                        Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Error,
                            $"Error en {algoritmoActual} (N={n:N0}).", n, algoritmoActual, mensajeError: ex.Message);
                    }

                    // 2. MergeSort (auxiliar único reutilizado) sobre el lote completo
                    algoritmoActual = mergeSort.NombreAlgoritmo;
                    cancellationToken.ThrowIfCancellationRequested();
                    Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Ejecutando,
                        $"Ejecutando {algoritmoActual} sobre {n:N0} registros...", n, algoritmoActual);
                    try
                    {
                        ResultadoOrdenamientoBenchmark r = MedirOrdenamiento(mergeSort, lote!, comparador, n, out _);
                        ordenamientos.Agregar(r);
                        pasosTerminados++;
                        Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Completado,
                            $"{algoritmoActual} sobre {n:N0} completado.", n, algoritmoActual, ordenamiento: r);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        pasosTerminados++;
                        Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Error,
                            $"Error en {algoritmoActual} (N={n:N0}).", n, algoritmoActual, mensajeError: ex.Message);
                    }

                    // 3. InsertionSort O(n²): real hasta 10,000; por encima se proyecta desde esa muestra
                    algoritmoActual = insertionSort.NombreAlgoritmo;
                    cancellationToken.ThrowIfCancellationRequested();
                    Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Ejecutando,
                        $"Ejecutando {algoritmoActual} para contraste (N={n:N0})...", n, algoritmoActual);
                    try
                    {
                        ResultadoOrdenamientoBenchmark r = MedirInsertionSortControlado(insertionSort, lote!, comparador, n);
                        ordenamientos.Agregar(r);
                        pasosTerminados++;
                        Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Completado,
                            $"{r.Algoritmo} completado.", n, r.Algoritmo, ordenamiento: r);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        pasosTerminados++;
                        Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Error,
                            $"Error en {algoritmoActual} (N={n:N0}).", n, algoritmoActual, mensajeError: ex.Message);
                    }

                    // 4. Búsqueda: Tabla Hash O(1) vs ABB O(log n) vs Secuencial O(n)
                    const string nombreBusqueda = "Búsqueda: Hash vs ABB vs Secuencial";
                    cancellationToken.ThrowIfCancellationRequested();
                    Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Ejecutando,
                        $"Evaluando búsquedas en {n:N0} registros...", n, nombreBusqueda);
                    try
                    {
                        ResultadoBusquedaBenchmark b = MedirBusquedas(lote!, n);
                        busquedas.Agregar(b);
                        pasosTerminados++;
                        Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Completado,
                            $"Búsquedas en {n:N0} completadas.", n, nombreBusqueda, busqueda: b);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        pasosTerminados++;
                        Notificar(progreso, pasosTerminados, totalPasos, EstadoEjecucion.Error,
                            $"Error en búsquedas (N={n:N0}).", n, nombreBusqueda, mensajeError: ex.Message);
                    }

                    // Liberación de memoria entre lotes: el lote de este tamaño ya no se necesita
                    lote = null;
                    LiberarMemoria();
                }

                progreso?.Report(new ProgresoBenchmark
                {
                    Porcentaje = 100,
                    Estado = EstadoEjecucion.Completado,
                    Etapa = "Banco de pruebas completado."
                });
            }
            catch (OperationCanceledException)
            {
                progreso?.Report(new ProgresoBenchmark
                {
                    Porcentaje = (pasosTerminados * 100) / totalPasos,
                    Estado = EstadoEjecucion.Cancelado,
                    Algoritmo = algoritmoActual,
                    Etapa = "Ejecución cancelada por el usuario. Los pasos terminados se conservan."
                });
                throw;
            }

            return (ordenamientos.ObtenerCopiaArreglo(), busquedas.ObtenerCopiaArreglo());
        }, cancellationToken);
    }

    /// <summary>
    /// Ordena un lote individual (usado por las pruebas rápidas de 10k / 50k / 100k).
    /// </summary>
    public ResultadoOrdenamientoBenchmark OrdenarLoteIndividual(
        Paquete[] loteOriginal,
        CriterioOrdenamiento criterio,
        IOrdenador<Paquete> ordenador)
    {
        ArgumentNullException.ThrowIfNull(loteOriginal);
        ArgumentNullException.ThrowIfNull(ordenador);

        Comparison<Paquete> comparador = ComparadoresPaquetes.ObtenerComparadorOrdenamiento(criterio);
        return MedirOrdenamiento(ordenador, loteOriginal, comparador, loteOriginal.Length, out _);
    }

    private static ResultadoOrdenamientoBenchmark MedirOrdenamiento(
        IOrdenador<Paquete> ordenador,
        Paquete[] loteBase,
        Comparison<Paquete> comparador,
        int nReportado,
        out Paquete[] copiaOrdenada)
    {
        var copia = new Paquete[loteBase.Length];
        Array.Copy(loteBase, copia, loteBase.Length);

        using Process proceso = Process.GetCurrentProcess();
        TimeSpan cpuInicio = proceso.TotalProcessorTime;
        var sw = Stopwatch.StartNew();

        long comparaciones = ordenador.Ordenar(copia, comparador);

        sw.Stop();
        TimeSpan cpuFin = proceso.TotalProcessorTime;
        double cpuMs = Math.Max(0.01, (cpuFin - cpuInicio).TotalMilliseconds);

        bool verificado = VerificarOrdenado(copia, comparador);
        double metricaTeorica = nReportado * Math.Log2(Math.Max(2, nReportado));

        // Memoria: arreglo de trabajo; MergeSort además usa un auxiliar del mismo tamaño
        bool usaAuxiliar = ordenador is MergeSortOrdenador<Paquete>;
        long memoria = (long)loteBase.Length * IntPtr.Size * (usaAuxiliar ? 2 : 1);

        copiaOrdenada = copia;
        return new ResultadoOrdenamientoBenchmark
        {
            TamanoLote = nReportado,
            Algoritmo = ordenador.NombreAlgoritmo,
            ComplejidadTeorica = ordenador.ComplejidadTeorica,
            TiempoWallMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3),
            TiempoCpuMs = Math.Round(cpuMs, 3),
            TiempoTicks = sw.Elapsed.Ticks,
            MemoriaEstimadaBytes = memoria,
            Comparaciones = comparaciones,
            MetricaTeoricaNormalizada = Math.Round(metricaTeorica, 2),
            EsMuestraControlada = false,
            VerificadoOrdenado = verificado
        };
    }

    private static ResultadoOrdenamientoBenchmark MedirInsertionSortControlado(
        InsertionSortOrdenador<Paquete> insertionSort,
        Paquete[] loteBase,
        Comparison<Paquete> comparador,
        int nObjetivo)
    {
        int nMedido = Math.Min(nObjetivo, LimiteInsertionSortDirecto);

        var muestra = new Paquete[nMedido];
        Array.Copy(loteBase, muestra, nMedido);

        using Process proceso = Process.GetCurrentProcess();
        TimeSpan cpuInicio = proceso.TotalProcessorTime;
        var sw = Stopwatch.StartNew();

        long comparacionesMuestra = insertionSort.Ordenar(muestra, comparador);

        sw.Stop();
        TimeSpan cpuFin = proceso.TotalProcessorTime;
        double cpuMuestraMs = Math.Max(0.01, (cpuFin - cpuInicio).TotalMilliseconds);
        bool verificado = VerificarOrdenado(muestra, comparador);

        bool extrapolado = nObjetivo > nMedido;
        double factorCuadratico = extrapolado ? Math.Pow((double)nObjetivo / nMedido, 2.0) : 1.0;

        return new ResultadoOrdenamientoBenchmark
        {
            TamanoLote = nObjetivo,
            Algoritmo = extrapolado
                ? $"{insertionSort.NombreAlgoritmo} [Medido {nMedido:N0} -> Proyectado O(n²) a {nObjetivo:N0}]"
                : insertionSort.NombreAlgoritmo,
            ComplejidadTeorica = insertionSort.ComplejidadTeorica,
            TiempoWallMs = Math.Round(sw.Elapsed.TotalMilliseconds * factorCuadratico, 3),
            TiempoCpuMs = Math.Round(cpuMuestraMs * factorCuadratico, 3),
            TiempoTicks = (long)(sw.Elapsed.Ticks * factorCuadratico),
            MemoriaEstimadaBytes = (long)nObjetivo * IntPtr.Size,
            Comparaciones = (long)(comparacionesMuestra * factorCuadratico),
            MetricaTeoricaNormalizada = (double)nObjetivo * nObjetivo,
            EsMuestraControlada = extrapolado,
            VerificadoOrdenado = verificado
        };
    }

    private static ResultadoBusquedaBenchmark MedirBusquedas(Paquete[] lote, int n)
    {
        var abb = new ArbolBinarioBusqueda<string, Paquete>();
        var tablaHash = new TablaHash<string, Paquete>(Math.Max(17, n / 4));

        for (int i = 0; i < lote.Length; i++)
        {
            abb.Insertar(lote[i].NumeroGuia, lote[i]);
            tablaHash.Insertar(lote[i].NumeroGuia, lote[i]);
        }

        // Consultas distribuidas a lo largo del lote
        var clavesConsulta = new string[NumConsultas];
        int paso = Math.Max(1, n / NumConsultas);
        for (int i = 0; i < NumConsultas; i++)
            clavesConsulta[i] = lote[(i * paso) % n].NumeroGuia;

        long totalCmpHash = 0;
        var swHash = Stopwatch.StartNew();
        for (int i = 0; i < NumConsultas; i++)
        {
            tablaHash.IntentarBuscar(clavesConsulta[i], out _, out int cmp);
            totalCmpHash += cmp;
        }
        swHash.Stop();

        long totalCmpAbb = 0;
        var swAbb = Stopwatch.StartNew();
        for (int i = 0; i < NumConsultas; i++)
        {
            abb.IntentarBuscar(clavesConsulta[i], out _, out int cmp);
            totalCmpAbb += cmp;
        }
        swAbb.Stop();

        long totalCmpSec = 0;
        var swSec = Stopwatch.StartNew();
        for (int i = 0; i < NumConsultas; i++)
        {
            string objetivo = clavesConsulta[i];
            BusquedaSecuencial.IntentarBuscar(
                lote,
                p => string.Equals(p.NumeroGuia, objetivo, StringComparison.Ordinal),
                out _,
                out int cmp);
            totalCmpSec += cmp;
        }
        swSec.Stop();

        return new ResultadoBusquedaBenchmark
        {
            TamanoLote = n,
            ConsultasEjecutadas = NumConsultas,
            TiempoHashMs = Math.Round(swHash.Elapsed.TotalMilliseconds, 4),
            TiempoAbbMs = Math.Round(swAbb.Elapsed.TotalMilliseconds, 4),
            TiempoSecuencialMs = Math.Round(swSec.Elapsed.TotalMilliseconds, 4),
            TicksHash = swHash.Elapsed.Ticks,
            TicksAbb = swAbb.Elapsed.Ticks,
            TicksSecuencial = swSec.Elapsed.Ticks,
            PromedioComparacionesHash = Math.Round((double)totalCmpHash / NumConsultas, 2),
            PromedioComparacionesAbb = Math.Round((double)totalCmpAbb / NumConsultas, 2),
            PromedioComparacionesSecuencial = Math.Round((double)totalCmpSec / NumConsultas, 2)
        };
    }

    private static Paquete[] ObtenerVistaPrevia(Paquete[] ordenado)
    {
        int cantidad = Math.Min(TamanoVistaPrevia, ordenado.Length);
        var vista = new Paquete[cantidad];
        Array.Copy(ordenado, vista, cantidad);
        return vista;
    }

    private static void Notificar(
        IProgress<ProgresoBenchmark>? progreso,
        int pasosTerminados,
        int totalPasos,
        string estado,
        string etapa,
        int tamanoLote,
        string algoritmo,
        ResultadoOrdenamientoBenchmark? ordenamiento = null,
        ResultadoBusquedaBenchmark? busqueda = null,
        Paquete[]? vistaPrevia = null,
        string? mensajeError = null)
    {
        progreso?.Report(new ProgresoBenchmark
        {
            Porcentaje = (pasosTerminados * 100) / totalPasos,
            Estado = estado,
            Etapa = etapa,
            TamanoLote = tamanoLote,
            Algoritmo = algoritmo,
            Ordenamiento = ordenamiento,
            Busqueda = busqueda,
            VistaPrevia = vistaPrevia,
            MensajeError = mensajeError
        });
    }

    /// <summary>
    /// Libera referencias y fuerza la recolección de basura entre lotes para no acumular memoria.
    /// </summary>
    private static void LiberarMemoria()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static bool VerificarOrdenado(Paquete[] arr, Comparison<Paquete> comparador)
    {
        for (int i = 1; i < arr.Length; i++)
        {
            if (comparador(arr[i - 1], arr[i]) > 0)
                return false;
        }
        return true;
    }
}
