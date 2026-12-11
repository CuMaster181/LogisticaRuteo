using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using LogisticaRuteo.Forms.Controles;
using LogisticaRuteo.Forms.Tema;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Services.Servicios;

namespace LogisticaRuteo.Forms;

/// <summary>
/// Ventana principal: navegación lateral fija con 6 módulos (incluye el módulo de pruebas del sistema).
/// Todo el layout usa <see cref="TableLayoutPanel"/> para que nada se encime al redimensionar.
/// </summary>
public sealed class MainForm : Form
{
    private static readonly string[] NombresNavegacion =
    [
        "1. Recepción y Pedidos",
        "2. Despacho, Flota y Pila",
        "3. Catálogo (ABB & Hash)",
        "4. Red Logística (Dijkstra)",
        "5. Ordenamiento y Benchmark",
        "6. Pruebas del Sistema"
    ];

    private static readonly string[] TitulosModulo =
    [
        "Módulo 1 · Almacenes, Recepción y Pedidos",
        "Módulo 2 · Despacho Priorizado, Ruta Consolidada, Flota y Auditoría",
        "Módulo 3 · Catálogo e Indexación (ABB y Tabla Hash)",
        "Módulo 4 · Red Logística de 4 niveles y Ruteo Óptimo (Grafo + Dijkstra)",
        "Módulo 5 · Ordenamiento Masivo y Banco de Pruebas (10k / 50k / 100k)",
        "Módulo 6 · Pruebas del Sistema (estructuras, grafos, ordenamiento y reglas de negocio)"
    ];

    private readonly ServicioAlmacenDespacho _almacen;
    private readonly ServicioCatalogoIndexacion _catalogo;
    private readonly ServicioRuteoLogistico _ruteo;
    private readonly ServicioDespachoRuta _despachoRuta;
    private readonly ServicioEdicionRed _edicion;
    private readonly BenchmarkService _benchmark;

    private readonly ModuloRecepcionControl _modRecepcion;
    private readonly ModuloDespachoControl _modDespacho;
    private readonly ModuloCatalogoControl _modCatalogo;
    private readonly ModuloRuteoControl _modRuteo;
    private readonly ModuloBenchmarkControl _modBenchmark;
    private readonly ModuloPruebasControl _modPruebas;

    private Panel _contenedorModulo = null!;
    private Label _lblTitulo = null!;
    private Label _lblKpi = null!;
    private Button[] _botonesNav = [];

    /// <summary>
    /// Inicializa los servicios, carga la demostración y construye la navegación.
    /// </summary>
    public MainForm()
    {
        _almacen = new ServicioAlmacenDespacho();
        _catalogo = new ServicioCatalogoIndexacion();
        _ruteo = new ServicioRuteoLogistico();
        _benchmark = new BenchmarkService();

        GeneradorDatosAleatorios.CargarDatosDemostracion(_almacen, _catalogo, _ruteo);
        _despachoRuta = new ServicioDespachoRuta(_almacen, _ruteo);
        _edicion = new ServicioEdicionRed(_ruteo, _almacen);

        Text = "Sistema de Gestión Logística y Ruteo Dinámico de Envíos — TecNM (.NET 10)";
        Font = TemaVisual.FuenteNormal;
        BackColor = TemaVisual.FondoContenido;
        MinimumSize = new Size(1100, 660);
        Size = new Size(1366, 768);
        StartPosition = FormStartPosition.CenterScreen;

        _modRecepcion = new ModuloRecepcionControl(_almacen, _catalogo, _ruteo, RefrescarTodosLosModulos);
        _modDespacho = new ModuloDespachoControl(_almacen, _despachoRuta, _ruteo, RefrescarTodosLosModulos);
        _modCatalogo = new ModuloCatalogoControl(_catalogo, _almacen);
        _modRuteo = new ModuloRuteoControl(_ruteo, _edicion, _despachoRuta, _almacen, RefrescarTodosLosModulos);
        _modBenchmark = new ModuloBenchmarkControl(_benchmark);
        _modPruebas = new ModuloPruebasControl();

        ConstruirLayoutPrincipal();
        MostrarModulo(0);
        RefrescarTodosLosModulos();
    }

    private void ConstruirLayoutPrincipal()
    {
        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0)
        };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // --- Barra lateral (ocupa las dos filas) ---
        var sidebar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaVisual.NavyOscuro,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0)
        };
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        var lblMarca = new Label
        {
            Text = "LOGÍSTICA & RUTEO\nTecNM · AED-1026 / IFE-1015",
            ForeColor = TemaVisual.CianAcento,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 8, 10, 4),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var navegacion = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = NombresNavegacion.Length + 1,
            BackColor = TemaVisual.NavyOscuro,
            Margin = new Padding(0, 6, 0, 0)
        };
        _botonesNav = new Button[NombresNavegacion.Length];
        for (int i = 0; i < NombresNavegacion.Length; i++)
        {
            navegacion.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            int idx = i;
            var btn = new Button
            {
                Text = "   " + NombresNavegacion[i],
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(203, 213, 225),
                BackColor = TemaVisual.NavyOscuro,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = TemaVisual.PizarraMedio;
            btn.Click += (_, _) => MostrarModulo(idx);
            _botonesNav[i] = btn;
            navegacion.Controls.Add(btn, 0, i);
        }
        navegacion.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        navegacion.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = TemaVisual.NavyOscuro }, 0, NombresNavegacion.Length);

        var btnJson = TemaVisual.CrearBoton("Guardar datos (JSON)", TemaVisual.CianPrimario);
        btnJson.Dock = DockStyle.Fill;
        btnJson.AutoSize = false;
        btnJson.Margin = new Padding(12, 8, 12, 8);
        btnJson.Click += (_, _) => GuardarJson();

        sidebar.Controls.Add(lblMarca, 0, 0);
        sidebar.Controls.Add(navegacion, 0, 1);
        sidebar.Controls.Add(btnJson, 0, 2);
        raiz.Controls.Add(sidebar, 0, 0);
        raiz.SetRowSpan(sidebar, 2);

        // --- Encabezado superior ---
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Padding = new Padding(18, 6, 18, 6),
            Margin = new Padding(0)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        _lblTitulo = new Label
        {
            Text = TitulosModulo[0],
            Font = TemaVisual.FuenteSubtitulo,
            ForeColor = TemaVisual.NavyOscuro,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        _lblKpi = new Label
        {
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = TemaVisual.CianPrimario,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            AutoEllipsis = true
        };
        header.Controls.Add(_lblTitulo, 0, 0);
        header.Controls.Add(_lblKpi, 1, 0);
        raiz.Controls.Add(header, 1, 0);

        // --- Contenedor central (un módulo visible a la vez) ---
        _contenedorModulo = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaVisual.FondoContenido,
            Margin = new Padding(0)
        };
        raiz.Controls.Add(_contenedorModulo, 1, 1);

        Controls.Add(raiz);
    }

    /// <summary>
    /// Exporta pedidos, red logística, flota y resultados del benchmark a un archivo JSON.
    /// </summary>
    private void GuardarJson()
    {
        try
        {
            using var dialogo = new SaveFileDialog
            {
                Filter = "Archivo JSON (*.json)|*.json",
                DefaultExt = "json",
                AddExtension = true,
                FileName = $"sistema_logistica_{DateTime.Now:yyyyMMdd_HHmm}.json"
            };
            if (dialogo.ShowDialog(this) != DialogResult.OK)
                return;

            _modBenchmark.ObtenerResultados(out ResultadoOrdenamientoBenchmark[] ordenamientos, out ResultadoBusquedaBenchmark[] busquedas);
            object datos = ExportadorArchivos.ConstruirDatosSistema(_almacen, _ruteo, ordenamientos, busquedas);
            File.WriteAllText(dialogo.FileName, ExportadorArchivos.SerializarJson(datos), new UTF8Encoding(false));
            MessageBox.Show(this, $"Datos guardados en:\n{dialogo.FileName}", "Guardar JSON", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"No se pudo guardar el JSON: {ex.Message}", "Guardar JSON", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void MostrarModulo(int indice)
    {
        for (int i = 0; i < _botonesNav.Length; i++)
        {
            bool activo = i == indice;
            _botonesNav[i].BackColor = activo ? TemaVisual.PizarraMedio : TemaVisual.NavyOscuro;
            _botonesNav[i].ForeColor = activo ? TemaVisual.CianAcento : Color.FromArgb(203, 213, 225);
        }

        Control modulo = indice switch
        {
            0 => _modRecepcion,
            1 => _modDespacho,
            2 => _modCatalogo,
            3 => _modRuteo,
            4 => _modBenchmark,
            _ => _modPruebas
        };

        _lblTitulo.Text = TitulosModulo[indice];
        if (indice == 3)
            _modRuteo.RefrescarEntregas();
        _contenedorModulo.Controls.Clear();
        _contenedorModulo.Controls.Add(modulo);
    }

    private void RefrescarTodosLosModulos()
    {
        _modRecepcion.RefrescarDatos();
        _modDespacho.RefrescarDatos();
        _modCatalogo.RefrescarDatos();
        _modRuteo.RefrescarDatos();

        _lblKpi.Text =
            $"Buffer: {_almacen.ObtenerBufferRecepcion().Length}  |  " +
            $"Cola: {_almacen.ObtenerColaPrioridadOrdenada().Length}  |  " +
            $"Pila: {_almacen.CantidadOperacionesReversibles}  |  " +
            $"Indexados: {_catalogo.TotalIndexados}  |  " +
            $"Red: {_ruteo.Grafo.CantidadNodos} nodos";
    }
}
