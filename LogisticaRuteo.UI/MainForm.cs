using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Services.Servicios;
using LogisticaRuteo.UI.Controles;
using LogisticaRuteo.UI.Tema;

namespace LogisticaRuteo.UI;

/// <summary>
/// Ventana principal de la plataforma logística con navegación lateral fija y 5 módulos interactivos.
/// </summary>
public sealed class MainForm : Form
{
    private readonly ServicioAlmacenDespacho _almacen;
    private readonly ServicioCatalogoIndexacion _catalogo;
    private readonly ServicioRuteoLogistico _ruteo;
    private readonly BenchmarkService _benchmark;

    private readonly ModuloRecepcionControl _modRecepcion;
    private readonly ModuloDespachoControl _modDespacho;
    private readonly ModuloCatalogoControl _modCatalogo;
    private readonly ModuloRuteoControl _modRuteo;
    private readonly ModuloBenchmarkControl _modBenchmark;

    private Panel _contenedorModulo = null!;
    private Label _lblTituloModulo = null!;
    private Label _lblKpiGlobal = null!;
    private Button[] _botonesNav = [];

    /// <summary>
    /// Inicializa la aplicación principal cargando servicios y datos de demostración.
    /// </summary>
    public MainForm()
    {
        _almacen = new ServicioAlmacenDespacho();
        _catalogo = new ServicioCatalogoIndexacion();
        _ruteo = new ServicioRuteoLogistico();
        _benchmark = new BenchmarkService();

        GeneradorDatosAleatorios.CargarDatosDemostracion(_almacen, _catalogo, _ruteo);

        Text = "Sistema de Gestión Logística y Ruteo Dinámico de Envíos — TecNM (.NET 10)";
        MinimumSize = new Size(1240, 760);
        Size = new Size(1380, 840);
        StartPosition = FormStartPosition.CenterScreen;
        Font = TemaVisual.FuenteNormal;

        _modRecepcion = new ModuloRecepcionControl(_almacen, _catalogo, _ruteo, RefrescarTodosLosModulos);
        _modDespacho = new ModuloDespachoControl(_almacen, RefrescarTodosLosModulos);
        _modCatalogo = new ModuloCatalogoControl(_catalogo);
        _modRuteo = new ModuloRuteoControl(_ruteo, RefrescarTodosLosModulos);
        _modBenchmark = new ModuloBenchmarkControl(_benchmark);

        ConstruirLayoutPrincipal();
        MostrarModulo(0);
        RefrescarTodosLosModulos();
    }

    private void ConstruirLayoutPrincipal()
    {
        // Barra lateral Navy
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 245,
            BackColor = TemaVisual.NavyOscuro,
            Padding = new Padding(0, 14, 0, 14)
        };

        var lblMarca = new Label
        {
            Text = "LOGÍSTICA & RUTEO\nTecNM · AED-1026 / IFE-1015",
            ForeColor = TemaVisual.CianAcento,
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(16, 4, 12, 8)
        };

        var panelBotones = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        string[] nombres =
        [
            "1. Recepción y Pedidos",
            "2. Despacho, Flota y Pila",
            "3. Catálogo (ABB & Hash)",
            "4. Red Logística (Dijkstra)",
            "5. Ordenamiento y Benchmark"
        ];

        _botonesNav = new Button[nombres.Length];
        for (int i = nombres.Length - 1; i >= 0; i--)
        {
            int idx = i;
            var btn = new Button
            {
                Text = "   " + nombres[i],
                Dock = DockStyle.Top,
                Height = 48,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(203, 213, 225),
                BackColor = TemaVisual.NavyOscuro,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.8F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = TemaVisual.PizarraMedio;
            btn.Click += (_, _) => MostrarModulo(idx);
            _botonesNav[i] = btn;
            panelBotones.Controls.Add(btn);
        }

        var lblPie = new Label
        {
            Text = "Motor 100% Propietario\nSin Colecciones Nativas",
            ForeColor = TemaVisual.TextoSecundario,
            Font = TemaVisual.FuentePequena,
            Dock = DockStyle.Bottom,
            Height = 46,
            Padding = new Padding(16, 0, 10, 0)
        };

        sidebar.Controls.Add(panelBotones);
        sidebar.Controls.Add(lblMarca);
        sidebar.Controls.Add(lblPie);

        // Encabezado superior
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = Color.White,
            Padding = new Padding(18, 8, 18, 8)
        };
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(TemaVisual.BordeSuave, 1);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        _lblTituloModulo = new Label
        {
            Text = "Módulo 1",
            Font = TemaVisual.FuenteTitulo,
            ForeColor = TemaVisual.NavyOscuro,
            Dock = DockStyle.Left,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _lblKpiGlobal = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = TemaVisual.CianPrimario,
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            Padding = new Padding(0, 8, 0, 0)
        };

        header.Controls.Add(_lblTituloModulo);
        header.Controls.Add(_lblKpiGlobal);

        // Contenedor central
        _contenedorModulo = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = TemaVisual.FondoContenido
        };

        Controls.Add(_contenedorModulo);
        Controls.Add(header);
        Controls.Add(sidebar);
    }

    private void MostrarModulo(int indice)
    {
        for (int i = 0; i < _botonesNav.Length; i++)
        {
            bool activo = i == indice;
            _botonesNav[i].BackColor = activo ? TemaVisual.PizarraMedio : TemaVisual.NavyOscuro;
            _botonesNav[i].ForeColor = activo ? TemaVisual.CianAcento : Color.FromArgb(203, 213, 225);
        }

        _contenedorModulo.Controls.Clear();
        Control modulo = indice switch
        {
            0 => _modRecepcion,
            1 => _modDespacho,
            2 => _modCatalogo,
            3 => _modRuteo,
            _ => _modBenchmark
        };

        _lblTituloModulo.Text = indice switch
        {
            0 => "Módulo 1 · Almacén, Recepción y Pedidos",
            1 => "Módulo 2 · Despacho Priorizado, Flota y Auditoría (Heap + Pila)",
            2 => "Módulo 3 · Catálogo e Indexación (ABB y Tabla Hash)",
            3 => "Módulo 4 · Red Logística y Ruteo Óptimo (Grafo + Dijkstra)",
            _ => "Módulo 5 · Ordenamiento Masivo y Banco de Pruebas (10k / 50k / 100k)"
        };

        _contenedorModulo.Controls.Add(modulo);
    }

    private void RefrescarTodosLosModulos()
    {
        _modRecepcion.RefrescarDatos();
        _modDespacho.RefrescarDatos();
        _modCatalogo.RefrescarDatos();
        _modRuteo.RefrescarDatos();

        _lblKpiGlobal.Text =
            $"Buffer: {_almacen.ObtenerBufferRecepcion().Length}  |  " +
            $"Cola Prioridad: {_almacen.ObtenerColaPrioridadOrdenada().Length}  |  " +
            $"Pila Auditoría: {_almacen.CantidadOperacionesReversibles}  |  " +
            $"Indexados: {_catalogo.TotalIndexados}  |  " +
            $"Red: {_ruteo.Grafo.CantidadNodos} nodos";
    }
}
