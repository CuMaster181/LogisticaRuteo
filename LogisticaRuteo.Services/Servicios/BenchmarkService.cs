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
/// Banco de pruebas automatizado para evaluar empíricamente algoritmos de ordenamiento
/// (QuickSort, MergeSort, InsertionSort) y búsqueda (Secuencial vs. ABB vs. Tabla Hash)
/// sobre lotes de 10,000, 50,000 y 100,000 registros con medición real de reloj y tiempo de CPU.
/// </summary>
public sealed class BenchmarkService
{
    /// <summary>
    /// Tamaños oficiales de lote exigidos por la especificación técnica.
    /// </summary>
    public static readonly int[] TamanosOficiales = [10_000, 50_000, 100_000];

    /// <summary>
    /// Ejecuta de manera asíncrona la batería completa de ordenamiento y búsqueda sobre 10k, 50k y 100k registros.
    /// </summary>
    public async Task<(ResultadoOrdenamientoBenchmark[] Ordenamientos, ResultadoBusquedaBenchmark[] Busquedas)>
        EjecutarBateriaCompletaAsync(
            CriterioOrdenamiento criterio,
            IProgress<ProgresoBenchmark>? progreso = null,
            CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            var resultadosOrdenamiento = new ArregloDinamicoPropio<ResultadoOrdenamientoBenchmark>(12);
            var resultadosBusqueda = new ArregloDinamicoPropio<ResultadoBusquedaBenchmark>(4);

            Comparison<Paquete> comparador = ComparadoresPaquetes.ObtenerComparadorOrdenamiento(criterio);
            var quickSort = new QuickSortOrdenador<Paquete>();
            var mergeSort = new MergeSortOrdenador<Paquete>();
            var insertionSort = new InsertionSortOrdenador<Paquete>();

            int totalEtapas = TamanosOficiales.Length * 4;
            int etapaActual = 0;

            for (int t = 0; t < TamanosOficiales.Length; t++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int n = TamanosOficiales[t];

                progreso?.Report(new ProgresoBenchmark
                {
                    Porcentaje = (etapaActual * 100) / totalEtapas,
                    Etapa = $"Generando lote aleatorio de {n:N0} paquetes..."
                });

                Paquete[] loteBase = GeneradorDatosAleatorios.GenerarLotePaquetes(n, semilla: 2026 + n);

                // 1. QuickSort sobre lote completo N
                etapaActual++;
                progreso?.Report(new ProgresoBenchmark
                {
                    Porcentaje = (etapaActual * 100) / totalEtapas,
                    Etapa = $"Ejecutando QuickSort sobre {n:N0} registros..."
                });
                resultadosOrdenamiento.Agregar(MedirOrdenamiento(quickSort, loteBase, comparador, n, esMuestraControlada: false));

                // 2. MergeSort sobre lote completo N
                etapaActual++;
                progreso?.Report(new ProgresoBenchmark
                {
                    Porcentaje = (etapaActual * 100) / totalEtapas,
                    Etapa = $"Ejecutando MergeSort sobre {n:N0} registros..."
                });
                resultadosOrdenamiento.Agregar(MedirOrdenamiento(mergeSort, loteBase, comparador, n, esMuestraControlada: false));

                // 3. InsertionSort O(n²): ejecución íntegra en 10,000; muestra controlada de 10,000 proyectada cuadráticamente para 50k y 100k
                etapaActual++;
                progreso?.Report(new ProgresoBenchmark
                {
                    Porcentaje = (etapaActual * 100) / totalEtapas,
                    Etapa = $"Ejecutando InsertionSort O(n²) para contraste en N={n:N0}..."
                });
                resultadosOrdenamiento.Agregar(MedirInsertionSortControlado(insertionSort, loteBase, comparador, n));

                // 4. Búsqueda: Tabla Hash O(1) vs ABB O(log n) vs Secuencial O(n)
                etapaActual++;
                progreso?.Report(new ProgresoBenchmark
                {
                    Porcentaje = (etapaActual * 100) / totalEtapas,
                    Etapa = $"Evaluando búsquedas (Hash vs ABB vs Secuencial) en {n:N0} registros..."
                });
                resultadosBusqueda.Agregar(MedirBusquedas(loteBase, n));
            }

            progreso?.Report(new ProgresoBenchmark
            {
                Porcentaje = 100,
                Etapa = "Banco de pruebas completado con éxito."
            });

            return (resultadosOrdenamiento.ObtenerCopiaArreglo(), resultadosBusqueda.ObtenerCopiaArreglo());
        }, cancellationToken);
    }

    /// <summary>
    /// Ordena un lote individual en memoria usando el algoritmo propio seleccionado.
    /// </summary>
    public ResultadoOrdenamientoBenchmark OrdenarLoteIndividual(
        Paquete[] loteOriginal,
        CriterioOrdenamiento criterio,
        IOrdenador<Paquete> ordenador)
    {
        ArgumentNullException.ThrowIfNull(loteOriginal);
        ArgumentNullException.ThrowIfNull(ordenador);

        Comparison<Paquete> comparador = ComparadoresPaquetes.ObtenerComparadorOrdenamiento(criterio);
        return MedirOrdenamiento(ordenador, loteOriginal, comparador, loteOriginal.Length, esMuestraControlada: false);
    }

    private static ResultadoOrdenamientoBenchmark MedirOrdenamiento(
        IOrdenador<Paquete> ordenador,
        Paquete[] loteBase,
        Comparison<Paquete> comparador,
        int nReportado,
        bool esMuestraControlada)
    {
        var copia = new Paquete[loteBase.Length];
        for (int i = 0; i < loteBase.Length; i++)
            copia[i] = loteBase[i];

        Process proceso = Process.GetCurrentProcess();
        TimeSpan cpuInicio = proceso.TotalProcessorTime;
        var sw = Stopwatch.StartNew();

        long comparaciones = ordenador.Ordenar(copia, comparador);

        sw.Stop();
        TimeSpan cpuFin = proceso.TotalProcessorTime;
        double cpuMs = Math.Max(0.01, (cpuFin - cpuInicio).TotalMilliseconds);

        bool verificado = VerificarOrdenado(copia, comparador);
        double metricaTeorica = nReportado * Math.Log2(Math.Max(2, nReportado));

        return new ResultadoOrdenamientoBenchmark
        {
            TamanoLote = nReportado,
            Algoritmo = ordenador.NombreAlgoritmo,
            ComplejidadTeorica = ordenador.ComplejidadTeorica,
            TiempoWallMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3),
            TiempoCpuMs = Math.Round(cpuMs, 3),
            Comparaciones = comparaciones,
            MetricaTeoricaNormalizada = Math.Round(metricaTeorica, 2),
            EsMuestraControlada = esMuestraControlada,
            VerificadoOrdenado = verificado
        };
    }

    private static ResultadoOrdenamientoBenchmark MedirInsertionSortControlado(
        InsertionSortOrdenador<Paquete> insertionSort,
        Paquete[] loteBase,
        Comparison<Paquete> comparador,
        int nObjetivo)
    {
        const int LimiteMuestraDirecta = 10_000;
        int nMedido = Math.Min(nObjetivo, LimiteMuestraDirecta);

        var muestra = new Paquete[nMedido];
        for (int i = 0; i < nMedido; i++)
            muestra[i] = loteBase[i];

        Process proceso = Process.GetCurrentProcess();
        TimeSpan cpuInicio = proceso.TotalProcessorTime;
        var sw = Stopwatch.StartNew();

        long comparacionesMuestra = insertionSort.Ordenar(muestra, comparador);

        sw.Stop();
        TimeSpan cpuFin = proceso.TotalProcessorTime;
        double cpuMuestraMs = Math.Max(0.01, (cpuFin - cpuInicio).TotalMilliseconds);
        bool verificado = VerificarOrdenado(muestra, comparador);

        bool extrapolado = nObjetivo > LimiteMuestraDirecta;
        double factorCuadratico = extrapolado ? Math.Pow((double)nObjetivo / nMedido, 2.0) : 1.0;

        return new ResultadoOrdenamientoBenchmark
        {
            TamanoLote = nObjetivo,
            Algoritmo = extrapolado
                ? $"{insertionSort.NombreAlgoritmo} [Muestra {nMedido:N0} -> Proy. O(n²)]"
                : insertionSort.NombreAlgoritmo,
            ComplejidadTeorica = insertionSort.ComplejidadTeorica,
            TiempoWallMs = Math.Round(sw.Elapsed.TotalMilliseconds * factorCuadratico, 3),
            TiempoCpuMs = Math.Round(cpuMuestraMs * factorCuadratico, 3),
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

        // Ejecutamos 250 consultas distribuidas uniformemente (inicio, medio, fin)
        const int NumConsultas = 250;
        var clavesConsulta = new string[NumConsultas];
        int paso = Math.Max(1, n / NumConsultas);
        for (int i = 0; i < NumConsultas; i++)
        {
            int idx = (i * paso) % n;
            clavesConsulta[i] = lote[idx].NumeroGuia;
        }

        // Hash O(1)
        long totalCmpHash = 0;
        var swHash = Stopwatch.StartNew();
        for (int i = 0; i < NumConsultas; i++)
        {
            tablaHash.IntentarBuscar(clavesConsulta[i], out _, out int cmp);
            totalCmpHash += cmp;
        }
        swHash.Stop();

        // ABB O(log n)
        long totalCmpAbb = 0;
        var swAbb = Stopwatch.StartNew();
        for (int i = 0; i < NumConsultas; i++)
        {
            abb.IntentarBuscar(clavesConsulta[i], out _, out int cmp);
            totalCmpAbb += cmp;
        }
        swAbb.Stop();

        // Secuencial O(n)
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
            PromedioComparacionesHash = Math.Round((double)totalCmpHash / NumConsultas, 2),
            PromedioComparacionesAbb = Math.Round((double)totalCmpAbb / NumConsultas, 2),
            PromedioComparacionesSecuencial = Math.Round((double)totalCmpSec / NumConsultas, 2)
        };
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
