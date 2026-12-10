using System.Diagnostics;
using System.Drawing.Imaging;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.DataStructures.Ordenamiento;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Services.Servicios;
using LogisticaRuteo.Forms.Tema;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Módulo 5: banco de pruebas empírico en tiempo real. Cada lote (10k, 50k, 100k) y cada algoritmo aparece
/// como fila "Ejecutando..." y se actualiza con sus tiempos exactos al terminar. Incluye cronómetro en vivo,
/// vista previa de 100 registros ordenados, gráfica progresiva y botón para detener de forma segura.
/// </summary>
public sealed class ModuloBenchmarkControl : UserControl
{
    private readonly BenchmarkService _benchmarkService;

    private ComboBox _cmbCriterio = null!;
    private Button _btnEjecutarCompleto = null!;
    private Button _btnCancelar = null!;
    private Button _btn10k = null!;
    private Button _btn50k = null!;
    private Button _btn100k = null!;
    private ProgressBar _pbProgreso = null!;
    private Label _lblEstado = null!;
    private Label _lblCronometro = null!;
    private DataGridView _gridOrdenamiento = null!;
    private DataGridView _gridBusquedas = null!;
    private DataGridView _gridVistaPrevia = null!;
    private Label _lblVistaPrevia = null!;
    private LienzoGraficaBenchmark _lienzoGrafica = null!;
    private ComboBox _cmbVistaGrafica = null!;
    private System.Windows.Forms.Timer _timer = null!;
    private TabControl _pestanasGrafica = null!;
    private readonly Stopwatch _cronometro = new();

    private CancellationTokenSource? _cts;
    private readonly ArregloDinamicoPropio<ResultadoOrdenamientoBenchmark> _acumOrdenamientos = new(12);
    private readonly ArregloDinamicoPropio<ResultadoBusquedaBenchmark> _acumBusquedas = new(4);
    private DataGridView? _gridEnCurso;
    private int _filaEnCurso = -1;

    /// <summary>
    /// Construye el módulo de benchmark sobre el servicio de banco de pruebas.
    /// </summary>
    public ModuloBenchmarkControl(BenchmarkService benchmarkService)
    {
        _benchmarkService = benchmarkService;

        BackColor = TemaVisual.FondoContenido;
        Dock = DockStyle.Fill;
        ConstruirInterfaz();
        _timer = new System.Windows.Forms.Timer { Interval = 100 };
        _timer.Tick += (_, _) => ActualizarCronometro();
        TemaVisual.ConfigurarModulo(this, new Size(1120, 900));
    }

    private void ConstruirInterfaz()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(14) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 270));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 420));

        // 1. Panel de control: ejecución completa, pruebas rápidas y cancelación
        Panel cardControl = TemaVisual.CrearTarjeta("Banco de pruebas empírico (10,000 | 50,000 | 100,000 registros aleatorios)", out Panel cuerpoControl);
        cardControl.Dock = DockStyle.Fill;
        cardControl.Margin = new Padding(0, 0, 0, 10);

        var tblControl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        var filaBotones = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 4, 0, 0) };
        _cmbCriterio = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 8, 8, 0) };
        _cmbCriterio.Items.Add(CriterioOrdenamiento.Peso);
        _cmbCriterio.Items.Add(CriterioOrdenamiento.CodigoPostal);
        _cmbCriterio.Items.Add(CriterioOrdenamiento.Urgencia);
        _cmbCriterio.SelectedIndex = 0;

        _btnEjecutarCompleto = TemaVisual.CrearBoton("Ejecutar benchmark completo", TemaVisual.CianPrimario);
        _btnEjecutarCompleto.Click += async (_, _) => await EjecutarBenchmarkCompletoAsync();

        _btnCancelar = TemaVisual.CrearBoton("Detener / Cancelar", TemaVisual.Carmesi);
        _btnCancelar.Enabled = false;
        _btnCancelar.Click += (_, _) => _cts?.Cancel();

        _btn10k = TemaVisual.CrearBoton("QuickSort 10k", TemaVisual.PizarraMedio);
        _btn10k.Click += async (_, _) => await EjecutarPruebaRapidaAsync(10_000);
        _btn50k = TemaVisual.CrearBoton("QuickSort 50k", TemaVisual.PizarraMedio);
        _btn50k.Click += async (_, _) => await EjecutarPruebaRapidaAsync(50_000);
        _btn100k = TemaVisual.CrearBoton("QuickSort 100k", TemaVisual.Esmeralda);
        _btn100k.Click += async (_, _) => await EjecutarPruebaRapidaAsync(100_000);

        _lblCronometro = new Label
        {
            Text = "Tiempo transcurrido: 00:00.0",
            AutoSize = true,
            Font = new Font("Consolas", 10F, FontStyle.Bold),
            ForeColor = TemaVisual.CianPrimario,
            Margin = new Padding(12, 12, 0, 0)
        };

        filaBotones.Controls.Add(new Label { Text = "Criterio:", AutoSize = true, Margin = new Padding(0, 12, 4, 0) });
        filaBotones.Controls.Add(_cmbCriterio);
        filaBotones.Controls.Add(_btnEjecutarCompleto);
        filaBotones.Controls.Add(_btnCancelar);
        filaBotones.Controls.Add(_btn10k);
        filaBotones.Controls.Add(_btn50k);
        filaBotones.Controls.Add(_btn100k);
        Button btnExcel = TemaVisual.CrearBoton("Exportar a Excel (.xlsx)", TemaVisual.Esmeralda);
        btnExcel.Click += (_, _) => ExportarExcel();
        filaBotones.Controls.Add(btnExcel);
        filaBotones.Controls.Add(_lblCronometro);

        _pbProgreso = new ProgressBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100 };
        _lblEstado = TemaVisual.CrearEtiquetaEstado(
            "Listo. Presione 'Ejecutar benchmark completo' para medir tiempos reales sin congelar la interfaz.",
            TemaVisual.TextoSecundario,
            TemaVisual.FuenteNormal);

        tblControl.Controls.Add(filaBotones, 0, 0);
        tblControl.Controls.Add(_pbProgreso, 0, 1);
        tblControl.Controls.Add(_lblEstado, 0, 2);
        cuerpoControl.Controls.Add(tblControl);

        // 2. Tablas en vivo: ordenamiento y búsqueda
        var splitTablas = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
        splitTablas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        splitTablas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        splitTablas.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel cardOrd = TemaVisual.CrearTarjeta("Ordenamiento: tiempos reales por lote y algoritmo (en vivo)", out Panel cuerpoOrd);
        cardOrd.Dock = DockStyle.Fill;
        cardOrd.Margin = new Padding(0, 0, 10, 0);
        _gridOrdenamiento = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridOrdenamiento);
        _gridOrdenamiento.Columns.Add("Tamano", "Tamaño");
        _gridOrdenamiento.Columns.Add("Algoritmo", "Algoritmo");
        _gridOrdenamiento.Columns.Add("Criterio", "Criterio");
        _gridOrdenamiento.Columns.Add("Reloj", "Reloj (ms)");
        _gridOrdenamiento.Columns.Add("Cpu", "CPU (ms)");
        _gridOrdenamiento.Columns.Add("Ticks", "Ticks");
        _gridOrdenamiento.Columns.Add("Complejidad", "Complejidad teórica");
        _gridOrdenamiento.Columns.Add("Memoria", "Memoria est.");
        _gridOrdenamiento.Columns.Add("Cmp", "Comparaciones");
        _gridOrdenamiento.Columns.Add("Estado", "Estado");
        _gridOrdenamiento.Columns["Tamano"]!.FillWeight = 60;
        _gridOrdenamiento.Columns["Estado"]!.FillWeight = 80;
        cuerpoOrd.Controls.Add(_gridOrdenamiento);

        Panel cardBusq = TemaVisual.CrearTarjeta("Búsqueda: Hash vs ABB vs Secuencial (250 consultas)", out Panel cuerpoBusq);
        cardBusq.Dock = DockStyle.Fill;
        _gridBusquedas = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridBusquedas);
        _gridBusquedas.Columns.Add("Tamano", "Tamaño");
        _gridBusquedas.Columns.Add("Hash", "Hash (ms)");
        _gridBusquedas.Columns.Add("Abb", "ABB (ms)");
        _gridBusquedas.Columns.Add("Sec", "Secuencial (ms)");
        _gridBusquedas.Columns.Add("Ticks", "Ticks H / A / S");
        _gridBusquedas.Columns.Add("Cmp", "Cmp. prom. H / A / S");
        _gridBusquedas.Columns.Add("Estado", "Estado");
        cuerpoBusq.Controls.Add(_gridBusquedas);

        splitTablas.Controls.Add(cardOrd, 0, 0);
        splitTablas.Controls.Add(cardBusq, 1, 0);

        // 3. Pestañas: gráfica comparativa y vista previa de registros ordenados
        Panel cardGrafica = TemaVisual.CrearTarjeta("Resultados gráficos y evidencia de ordenamiento", out Panel cuerpoGrafica);
        cardGrafica.Dock = DockStyle.Fill;

        var pestanas = new TabControl { Dock = DockStyle.Fill, Font = TemaVisual.FuenteNormal };
        _pestanasGrafica = pestanas;

        var tabGrafica = new TabPage("Gráfica comparativa (empírica vs teórica)");
        var tblGrafica = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        tblGrafica.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        tblGrafica.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _cmbVistaGrafica = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbVistaGrafica.Items.Add("Ordenamiento: QuickSort vs MergeSort vs curva teórica O(n log n)");
        _cmbVistaGrafica.Items.Add("Ordenamiento: O(n log n) vs InsertionSort O(n²)");
        _cmbVistaGrafica.Items.Add("Búsqueda: tabla hash O(1) vs ABB O(log n) vs secuencial O(n)");
        _cmbVistaGrafica.SelectedIndex = 0;

        _lienzoGrafica = new LienzoGraficaBenchmark { Dock = DockStyle.Fill };
        _cmbVistaGrafica.SelectedIndexChanged += (_, _) => RefrescarGrafica();

        tblGrafica.Controls.Add(_cmbVistaGrafica, 0, 0);
        tblGrafica.Controls.Add(_lienzoGrafica, 0, 1);
        tabGrafica.Controls.Add(tblGrafica);

        var tabVista = new TabPage("Vista previa: primeros 100 registros ordenados");
        var tblVista = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        tblVista.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        tblVista.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _lblVistaPrevia = TemaVisual.CrearEtiquetaEstado(
            "Se mostrará aquí la muestra tras completar QuickSort (solo 100 filas, nunca los lotes completos).",
            TemaVisual.TextoSecundario, TemaVisual.FuentePequena);
        _gridVistaPrevia = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridVistaPrevia);
        _gridVistaPrevia.Columns.Add("Pos", "#");
        _gridVistaPrevia.Columns.Add("Guia", "Guía");
        _gridVistaPrevia.Columns.Add("Servicio", "Servicio");
        _gridVistaPrevia.Columns.Add("Peso", "Peso (kg)");
        _gridVistaPrevia.Columns.Add("CP", "C.P.");
        _gridVistaPrevia.Columns.Add("Urgencia", "Urgencia");
        _gridVistaPrevia.Columns.Add("Clave", "Clave de orden");
        _gridVistaPrevia.Columns["Pos"]!.FillWeight = 40;
        tblVista.Controls.Add(_lblVistaPrevia, 0, 0);
        tblVista.Controls.Add(_gridVistaPrevia, 0, 1);
        tabVista.Controls.Add(tblVista);

        pestanas.TabPages.Add(tabGrafica);
        pestanas.TabPages.Add(tabVista);
        cuerpoGrafica.Controls.Add(pestanas);

        layout.Controls.Add(cardControl, 0, 0);
        layout.Controls.Add(splitTablas, 0, 1);
        layout.Controls.Add(cardGrafica, 0, 2);
        Controls.Add(layout);
    }

    private async Task EjecutarBenchmarkCompletoAsync()
    {
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        LimpiarResultados();
        ConfigurarEstadoEjecucion(true);

        var criterio = (CriterioOrdenamiento)(_cmbCriterio.SelectedItem ?? CriterioOrdenamiento.Peso);
        // Progress<T> se crea en el hilo de la interfaz: cada reporte se aplica aquí, fila por fila.
        var progreso = new Progress<ProgresoBenchmark>(AplicarProgreso);

        _cronometro.Restart();
        _timer.Start();
        try
        {
            await _benchmarkService.EjecutarBateriaCompletaAsync(criterio, progreso, _cts.Token);
            _lblEstado.Text = "Benchmark completado. Todas las filas muestran su resultado real.";
        }
        catch (OperationCanceledException)
        {
            MarcarFilaEnCurso(EstadoEjecucion.Cancelado);
            _lblEstado.Text = "Ejecución cancelada por el usuario. Los pasos completados se conservan.";
        }
        catch (Exception ex)
        {
            _lblEstado.Text = $"El benchmark se interrumpió: {ex.Message}";
        }
        finally
        {
            _cronometro.Stop();
            _timer.Stop();
            ActualizarCronometro();
            ConfigurarEstadoEjecucion(false);
        }
    }

    /// <summary>
    /// Aplica un reporte del servicio: agrega la fila "Ejecutando..." al iniciar un paso y la completa al terminar.
    /// </summary>
    private void AplicarProgreso(ProgresoBenchmark p)
    {
        _pbProgreso.Value = Math.Clamp(p.Porcentaje, 0, 100);
        _lblEstado.Text = p.Etapa;

        bool esBusqueda = p.Algoritmo.StartsWith("Búsqueda", StringComparison.Ordinal);
        bool esGeneracion = p.Algoritmo == "Generación de datos";

        switch (p.Estado)
        {
            case EstadoEjecucion.Ejecutando:
                if (esGeneracion)
                    return;
                if (esBusqueda)
                {
                    _gridEnCurso = _gridBusquedas;
                    _filaEnCurso = _gridBusquedas.Rows.Add(
                        p.TamanoLote.ToString("N0"), "—", "—", "—", "—", "—", EstadoEjecucion.Ejecutando);
                }
                else
                {
                    _gridEnCurso = _gridOrdenamiento;
                    _filaEnCurso = _gridOrdenamiento.Rows.Add(
                        p.TamanoLote.ToString("N0"), p.Algoritmo, CriterioActual(), "—", "—", "—", "—", "—", "—", EstadoEjecucion.Ejecutando);
                }
                ColorearFila(_gridEnCurso, _filaEnCurso, TemaVisual.AmbarSuave);
                break;

            case EstadoEjecucion.Completado:
                if (p.Ordenamiento is { } o)
                {
                    _acumOrdenamientos.Agregar(o);
                    CompletarFilaOrdenamiento(o);
                    if (p.VistaPrevia is { } vista)
                        MostrarVistaPrevia(vista, o);
                    RefrescarGrafica();
                }
                else if (p.Busqueda is { } b)
                {
                    _acumBusquedas.Agregar(b);
                    CompletarFilaBusqueda(b);
                    RefrescarGrafica();
                }
                break;

            case EstadoEjecucion.Error:
                if (_filaEnCurso >= 0 && _gridEnCurso is not null)
                {
                    _gridEnCurso.Rows[_filaEnCurso].Cells[_gridEnCurso.Columns.Count - 1].Value = $"ERROR: {p.MensajeError}";
                    ColorearFila(_gridEnCurso, _filaEnCurso, Color.FromArgb(254, 226, 226));
                    _gridEnCurso.Rows[_filaEnCurso].Cells[_gridEnCurso.Columns.Count - 1].Style.ForeColor = TemaVisual.Carmesi;
                }
                _lblEstado.Text = $"Paso con error (se continúa con el siguiente): {p.MensajeError}";
                _filaEnCurso = -1;
                _gridEnCurso = null;
                break;

            case EstadoEjecucion.Cancelado:
                MarcarFilaEnCurso(EstadoEjecucion.Cancelado);
                break;
        }
    }

    private void CompletarFilaOrdenamiento(ResultadoOrdenamientoBenchmark o)
    {
        if (_filaEnCurso < 0 || _gridEnCurso is null)
            return;
        DataGridViewRow fila = _gridOrdenamiento.Rows[_filaEnCurso];
        fila.Cells["Tamano"].Value = o.TamanoLote.ToString("N0");
        fila.Cells["Algoritmo"].Value = o.Algoritmo;
        fila.Cells["Reloj"].Value = o.TiempoWallMs.ToString("F3");
        fila.Cells["Cpu"].Value = o.TiempoCpuMs.ToString("F3");
        fila.Cells["Ticks"].Value = o.TiempoTicks.ToString("N0");
        fila.Cells["Complejidad"].Value = o.ComplejidadTeorica;
        fila.Cells["Memoria"].Value = FormatearBytes(o.MemoriaEstimadaBytes);
        fila.Cells["Cmp"].Value = o.Comparaciones.ToString("N0");
        fila.Cells["Estado"].Value = o.VerificadoOrdenado ? "Completado (verificado)" : "Completado (NO verificado)";
        ColorearFila(_gridOrdenamiento, _filaEnCurso, o.VerificadoOrdenado ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 243, 199));
        _filaEnCurso = -1;
        _gridEnCurso = null;
    }

    private void CompletarFilaBusqueda(ResultadoBusquedaBenchmark b)
    {
        if (_filaEnCurso < 0)
            return;
        DataGridViewRow fila = _gridBusquedas.Rows[_filaEnCurso];
        fila.Cells["Tamano"].Value = b.TamanoLote.ToString("N0");
        fila.Cells["Hash"].Value = b.TiempoHashMs.ToString("F4");
        fila.Cells["Abb"].Value = b.TiempoAbbMs.ToString("F4");
        fila.Cells["Sec"].Value = b.TiempoSecuencialMs.ToString("F4");
        fila.Cells["Ticks"].Value = $"{b.TicksHash:N0} / {b.TicksAbb:N0} / {b.TicksSecuencial:N0}";
        fila.Cells["Cmp"].Value = $"{b.PromedioComparacionesHash:F2} / {b.PromedioComparacionesAbb:F2} / {b.PromedioComparacionesSecuencial:F2}";
        fila.Cells["Estado"].Value = EstadoEjecucion.Completado;
        ColorearFila(_gridBusquedas, _filaEnCurso, Color.FromArgb(220, 252, 231));
        _filaEnCurso = -1;
        _gridEnCurso = null;
    }

    private void MostrarVistaPrevia(Paquete[] vista, ResultadoOrdenamientoBenchmark o)
    {
        _gridVistaPrevia.Rows.Clear();
        string criterio = CriterioActual();
        _lblVistaPrevia.Text =
            $"Primeros {vista.Length} registros ordenados por {criterio} con {o.Algoritmo} (N={o.TamanoLote:N0}). " +
            "Muestra de solo lectura; el lote completo no se carga en la tabla.";

        for (int i = 0; i < vista.Length; i++)
        {
            Paquete p = vista[i];
            string clave = criterio switch
            {
                "CodigoPostal" => p.CodigoPostal.ToString("D5"),
                "Urgencia" => p.NivelUrgencia.ToString(),
                _ => p.PesoKg.ToString("F2")
            };
            _gridVistaPrevia.Rows.Add(i + 1, p.NumeroGuia, p.Servicio.ToString(), p.PesoKg.ToString("F2"),
                p.CodigoPostal.ToString("D5"), p.NivelUrgencia, clave);
        }
    }

    private void MarcarFilaEnCurso(string estado)
    {
        if (_filaEnCurso < 0 || _gridEnCurso is null)
            return;
        int ultima = _gridEnCurso.Columns.Count - 1;
        _gridEnCurso.Rows[_filaEnCurso].Cells[ultima].Value = estado;
        ColorearFila(_gridEnCurso, _filaEnCurso, Color.FromArgb(241, 245, 249));
        _filaEnCurso = -1;
        _gridEnCurso = null;
    }

    /// <summary>
    /// Devuelve copias de los resultados medidos hasta el momento (para exportación).
    /// </summary>
    public void ObtenerResultados(out ResultadoOrdenamientoBenchmark[] ordenamientos, out ResultadoBusquedaBenchmark[] busquedas)
    {
        ordenamientos = _acumOrdenamientos.ObtenerCopiaArreglo();
        busquedas = _acumBusquedas.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Exporta las tablas de resultados y la gráfica renderizada a un libro de Excel (.xlsx).
    /// </summary>
    private void ExportarExcel()
    {
        ObtenerResultados(out ResultadoOrdenamientoBenchmark[] ordenamientos, out ResultadoBusquedaBenchmark[] busquedas);
        if (ordenamientos.Length == 0 && busquedas.Length == 0)
        {
            MessageBox.Show(this, "Primero ejecute el benchmark para tener resultados que exportar.", "Exportar a Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            using var dialogo = new SaveFileDialog
            {
                Filter = "Libro de Excel (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                AddExtension = true,
                FileName = $"benchmark_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };
            if (dialogo.ShowDialog(this) != DialogResult.OK)
                return;

            // La gráfica se dibuja en su pestaña: se muestra la primera y se captura el panel tal como se ve.
            _pestanasGrafica.SelectedIndex = 0;
            int ancho = Math.Max(640, _lienzoGrafica.Width);
            int alto = Math.Max(400, _lienzoGrafica.Height);
            using var imagen = new Bitmap(ancho, alto);
            _lienzoGrafica.DrawToBitmap(imagen, new Rectangle(0, 0, ancho, alto));
            using var memoria = new MemoryStream();
            imagen.Save(memoria, ImageFormat.Png);

            ExportadorArchivos.GuardarBenchmarkExcel(dialogo.FileName, ordenamientos, busquedas, memoria.ToArray(), ancho, alto);
            _lblEstado.Text = $"Excel exportado: {dialogo.FileName}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"No se pudo exportar el Excel: {ex.Message}", "Exportar a Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RefrescarGrafica()
    {
        _lienzoGrafica.ActualizarDatos(
            _acumOrdenamientos.ObtenerCopiaArreglo(),
            _acumBusquedas.ObtenerCopiaArreglo(),
            _cmbVistaGrafica.SelectedIndex);
    }

    private async Task EjecutarPruebaRapidaAsync(int n)
    {
        ConfigurarEstadoEjecucion(true);
        var criterio = (CriterioOrdenamiento)(_cmbCriterio.SelectedItem ?? CriterioOrdenamiento.Peso);
        _lblEstado.Text = $"Generando y ordenando {n:N0} paquetes con QuickSort propio...";
        _pbProgreso.Value = 30;
        int filaRapida = _gridOrdenamiento.Rows.Add(
            n.ToString("N0"), "QuickSort (Mediana de 3)", criterio.ToString(), "…", "…", "…", "…", "…", "…", EstadoEjecucion.Ejecutando);
        ColorearFila(_gridOrdenamiento, filaRapida, TemaVisual.AmbarSuave);

        try
        {
            ResultadoOrdenamientoBenchmark res = await Task.Run(() =>
            {
                Paquete[] lote = GeneradorDatosAleatorios.GenerarLotePaquetes(n, semilla: n);
                return _benchmarkService.OrdenarLoteIndividual(lote, criterio, new QuickSortOrdenador<Paquete>());
            });

            _acumOrdenamientos.Agregar(res);
            DataGridViewRow fila = _gridOrdenamiento.Rows[filaRapida];
            fila.Cells["Reloj"].Value = res.TiempoWallMs.ToString("F3");
            fila.Cells["Cpu"].Value = res.TiempoCpuMs.ToString("F3");
            fila.Cells["Ticks"].Value = res.TiempoTicks.ToString("N0");
            fila.Cells["Complejidad"].Value = res.ComplejidadTeorica;
            fila.Cells["Memoria"].Value = FormatearBytes(res.MemoriaEstimadaBytes);
            fila.Cells["Cmp"].Value = res.Comparaciones.ToString("N0");
            fila.Cells["Estado"].Value = res.VerificadoOrdenado ? "Completado (verificado)" : "Completado (NO verificado)";
            ColorearFila(_gridOrdenamiento, filaRapida, Color.FromArgb(220, 252, 231));

            _pbProgreso.Value = 100;
            _lblEstado.Text = $"Lote de {n:N0} ordenado por {criterio} en {res.TiempoWallMs:F2} ms ({res.Comparaciones:N0} comparaciones). Verificado={res.VerificadoOrdenado}.";
            RefrescarGrafica();
        }
        catch (Exception ex)
        {
            DataGridViewRow fila = _gridOrdenamiento.Rows[filaRapida];
            fila.Cells["Estado"].Value = $"ERROR: {ex.Message}";
            ColorearFila(_gridOrdenamiento, filaRapida, Color.FromArgb(254, 226, 226));
            _lblEstado.Text = $"La prueba rápida falló: {ex.Message}";
        }
        finally
        {
            ConfigurarEstadoEjecucion(false);
        }
    }

    private void LimpiarResultados()
    {
        _gridOrdenamiento.Rows.Clear();
        _gridBusquedas.Rows.Clear();
        _gridVistaPrevia.Rows.Clear();
        _lblVistaPrevia.Text = "Se mostrará aquí la muestra tras completar QuickSort (solo 100 filas, nunca los lotes completos).";
        _acumOrdenamientos.Limpiar();
        _acumBusquedas.Limpiar();
        _filaEnCurso = -1;
        _gridEnCurso = null;
        _pbProgreso.Value = 0;
        RefrescarGrafica();
    }

    private void ConfigurarEstadoEjecucion(bool ejecutando)
    {
        _btnEjecutarCompleto.Enabled = !ejecutando;
        _btn10k.Enabled = !ejecutando;
        _btn50k.Enabled = !ejecutando;
        _btn100k.Enabled = !ejecutando;
        _cmbCriterio.Enabled = !ejecutando;
        _btnCancelar.Enabled = ejecutando;
    }

    private void ActualizarCronometro()
    {
        TimeSpan t = _cronometro.Elapsed;
        _lblCronometro.Text = $"Tiempo transcurrido: {(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 100}";
    }

    private string CriterioActual() => (_cmbCriterio.SelectedItem ?? CriterioOrdenamiento.Peso).ToString() ?? string.Empty;

    private static void ColorearFila(DataGridView grid, int fila, Color color)
    {
        if (fila >= 0 && fila < grid.Rows.Count)
            grid.Rows[fila].DefaultCellStyle.BackColor = color;
    }

    private static string FormatearBytes(long bytes)
    {
        if (bytes >= 1024L * 1024)
            return $"{bytes / (1024.0 * 1024.0):F2} MB";
        return $"{bytes / 1024.0:F1} KB";
    }

    private sealed class LienzoGraficaBenchmark : Panel
    {
        private ResultadoOrdenamientoBenchmark[] _ord = [];
        private ResultadoBusquedaBenchmark[] _busq = [];
        private int _modo;

        public LienzoGraficaBenchmark()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            Resize += (_, _) => Invalidate();
        }

        public void ActualizarDatos(ResultadoOrdenamientoBenchmark[] ord, ResultadoBusquedaBenchmark[] busq, int modo)
        {
            _ord = ord;
            _busq = busq;
            _modo = modo;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_ord.Length == 0 && _busq.Length == 0)
            {
                using var f = new Font("Segoe UI", 10F, FontStyle.Italic);
                g.DrawString("Ejecute el Banco Completo (10k / 50k / 100k) para visualizar las curvas empíricas vs teóricas.",
                    f, Brushes.Gray, 24, Height / 2 - 12);
                return;
            }

            int mIzq = 68, mDer = 24, mSup = 26, mInf = 38;
            int w = Math.Max(120, Width - mIzq - mDer);
            int h = Math.Max(80, Height - mSup - mInf);

            // Ejes y cuadrícula
            using var penEje = new Pen(TemaVisual.PizarraMedio, 1.5F);
            using var penGrid = new Pen(TemaVisual.BordeSuave, 1F) { DashStyle = DashStyle.Dot };
            using var fontEje = new Font("Segoe UI", 8F);

            g.DrawLine(penEje, mIzq, mSup, mIzq, mSup + h);
            g.DrawLine(penEje, mIzq, mSup + h, mIzq + w, mSup + h);

            if (_modo == 2 && _busq.Length > 0)
            {
                DibujarGraficaBusqueda(g, mIzq, mSup, w, h, penGrid, fontEje);
            }
            else if (_ord.Length > 0)
            {
                DibujarGraficaOrdenamiento(g, mIzq, mSup, w, h, penGrid, fontEje, incluirCuadratico: _modo == 1);
            }
        }

        private void DibujarGraficaOrdenamiento(
            Graphics g,
            int mIzq,
            int mSup,
            int w,
            int h,
            Pen penGrid,
            Font fontEje,
            bool incluirCuadratico)
        {
            int[] tamanos = BenchmarkService.TamanosOficiales;
            var ysQuick = new double[tamanos.Length];
            var ysMerge = new double[tamanos.Length];
            var ysInsert = new double[tamanos.Length];
            var ysTeorica = new double[tamanos.Length];

            for (int t = 0; t < tamanos.Length; t++)
            {
                int n = tamanos[t];
                for (int i = 0; i < _ord.Length; i++)
                {
                    if (_ord[i].TamanoLote != n) continue;
                    if (_ord[i].Algoritmo.StartsWith("QuickSort", StringComparison.Ordinal))
                        ysQuick[t] = _ord[i].TiempoWallMs;
                    else if (_ord[i].Algoritmo.StartsWith("MergeSort", StringComparison.Ordinal))
                        ysMerge[t] = _ord[i].TiempoWallMs;
                    else if (_ord[i].Algoritmo.StartsWith("InsertionSort", StringComparison.Ordinal))
                        ysInsert[t] = _ord[i].TiempoWallMs;
                }
            }

            // Escalamos la curva teórica O(n log n) al punto inicial de QuickSort para comparar pendiente real vs teórica
            double baseNLogN = tamanos[0] * Math.Log2(tamanos[0]);
            for (int t = 0; t < tamanos.Length; t++)
            {
                double nLogN = tamanos[t] * Math.Log2(tamanos[t]);
                ysTeorica[t] = ysQuick[0] * (nLogN / Math.Max(1.0, baseNLogN));
            }

            double maxY = 1.0;
            for (int t = 0; t < tamanos.Length; t++)
            {
                maxY = Math.Max(maxY, Math.Max(ysQuick[t], Math.Max(ysMerge[t], ysTeorica[t])));
                if (incluirCuadratico)
                    maxY = Math.Max(maxY, ysInsert[t]);
            }
            maxY *= 1.15;

            DibujarGrillaY(g, mIzq, mSup, w, h, maxY, "ms", penGrid, fontEje);
            DibujarEtiquetasX(g, mIzq, mSup, w, h, tamanos, fontEje);

            TrazarSerie(g, mIzq, mSup, w, h, tamanos, ysQuick, maxY, TemaVisual.CianPrimario, false);
            TrazarSerie(g, mIzq, mSup, w, h, tamanos, ysMerge, maxY, TemaVisual.Esmeralda, false);
            TrazarSerie(g, mIzq, mSup, w, h, tamanos, ysTeorica, maxY, TemaVisual.AmbarPrioridad, true);
            if (incluirCuadratico)
                TrazarSerie(g, mIzq, mSup, w, h, tamanos, ysInsert, maxY, TemaVisual.Carmesi, false);

            // Leyenda
            int lx = mIzq + 16;
            DibujarItemLeyenda(g, ref lx, 6, "QuickSort (Empírico)", TemaVisual.CianPrimario);
            DibujarItemLeyenda(g, ref lx, 6, "MergeSort (Empírico)", TemaVisual.Esmeralda);
            DibujarItemLeyenda(g, ref lx, 6, "Teórica O(n log n)", TemaVisual.AmbarPrioridad);
            if (incluirCuadratico)
                DibujarItemLeyenda(g, ref lx, 6, "InsertionSort O(n²)", TemaVisual.Carmesi);
        }

        private void DibujarGraficaBusqueda(Graphics g, int mIzq, int mSup, int w, int h, Pen penGrid, Font fontEje)
        {
            int[] tamanos = new int[_busq.Length];
            var ysHash = new double[_busq.Length];
            var ysAbb = new double[_busq.Length];
            var ysSec = new double[_busq.Length];

            double maxY = 0.01;
            for (int i = 0; i < _busq.Length; i++)
            {
                tamanos[i] = _busq[i].TamanoLote;
                ysHash[i] = _busq[i].TiempoHashMs;
                ysAbb[i] = _busq[i].TiempoAbbMs;
                ysSec[i] = _busq[i].TiempoSecuencialMs;
                maxY = Math.Max(maxY, Math.Max(ysHash[i], Math.Max(ysAbb[i], ysSec[i])));
            }
            maxY *= 1.15;

            DibujarGrillaY(g, mIzq, mSup, w, h, maxY, "ms", penGrid, fontEje);
            DibujarEtiquetasX(g, mIzq, mSup, w, h, tamanos, fontEje);

            TrazarSerie(g, mIzq, mSup, w, h, tamanos, ysSec, maxY, TemaVisual.Carmesi, false);
            TrazarSerie(g, mIzq, mSup, w, h, tamanos, ysAbb, maxY, TemaVisual.AmbarPrioridad, false);
            TrazarSerie(g, mIzq, mSup, w, h, tamanos, ysHash, maxY, TemaVisual.Esmeralda, false);

            int lx = mIzq + 16;
            DibujarItemLeyenda(g, ref lx, 6, "Secuencial O(n)", TemaVisual.Carmesi);
            DibujarItemLeyenda(g, ref lx, 6, "ABB O(log n)", TemaVisual.AmbarPrioridad);
            DibujarItemLeyenda(g, ref lx, 6, "Tabla Hash O(1)", TemaVisual.Esmeralda);
        }

        private static void DibujarGrillaY(Graphics g, int mIzq, int mSup, int w, int h, double maxY, string unidad, Pen penGrid, Font fontEje)
        {
            for (int i = 1; i <= 4; i++)
            {
                float y = mSup + h - (h * i / 4F);
                g.DrawLine(penGrid, mIzq, y, mIzq + w, y);
                double val = maxY * i / 4.0;
                g.DrawString($"{val:F1} {unidad}", fontEje, Brushes.DimGray, 4, y - 7);
            }
        }

        private static void DibujarEtiquetasX(Graphics g, int mIzq, int mSup, int w, int h, int[] tamanos, Font fontEje)
        {
            for (int i = 0; i < tamanos.Length; i++)
            {
                float x = mIzq + (tamanos.Length == 1 ? w / 2F : (w * (i + 0.1F)) / (tamanos.Length - 0.8F));
                string txt = $"{tamanos[i]:N0}";
                SizeF sz = g.MeasureString(txt, fontEje);
                g.DrawString(txt, fontEje, Brushes.DimGray, x - sz.Width / 2F, mSup + h + 6);
            }
        }

        private static void TrazarSerie(Graphics g, int mIzq, int mSup, int w, int h, int[] xs, double[] ys, double maxY, Color color, bool punteada)
        {
            if (xs.Length == 0) return;
            var pts = new PointF[xs.Length];
            for (int i = 0; i < xs.Length; i++)
            {
                float x = mIzq + (xs.Length == 1 ? w / 2F : (w * (i + 0.1F)) / (xs.Length - 0.8F));
                float y = mSup + h - (float)((ys[i] / maxY) * h);
                pts[i] = new PointF(x, Math.Clamp(y, mSup, mSup + h));
            }

            using var pen = new Pen(color, 2.5F);
            if (punteada) pen.DashStyle = DashStyle.Dash;
            if (pts.Length > 1)
                g.DrawLines(pen, pts);

            using var brush = new SolidBrush(color);
            for (int i = 0; i < pts.Length; i++)
                g.FillEllipse(brush, pts[i].X - 4, pts[i].Y - 4, 8, 8);
        }

        private static void DibujarItemLeyenda(Graphics g, ref int x, int y, string texto, Color color)
        {
            using var brush = new SolidBrush(color);
            using var font = new Font("Segoe UI", 8F, FontStyle.Bold);
            g.FillRectangle(brush, x, y + 3, 12, 10);
            g.DrawString(texto, font, Brushes.Black, x + 16, y);
            x += 16 + (int)g.MeasureString(texto, font).Width + 16;
        }
    }
}
