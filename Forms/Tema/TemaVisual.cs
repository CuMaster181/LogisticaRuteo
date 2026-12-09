using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Forms.Tema;

/// <summary>
/// Paleta corporativa, fuentes y utilidades de estilo y maquetación para la interfaz WinForms.
/// Las tarjetas usan <see cref="TableLayoutPanel"/> con filas explícitas para evitar recortes por orden de docking.
/// </summary>
public static class TemaVisual
{
    public static readonly Color NavyOscuro = Color.FromArgb(15, 23, 42);
    public static readonly Color PizarraMedio = Color.FromArgb(30, 41, 59);
    public static readonly Color PizarraSuave = Color.FromArgb(51, 65, 85);
    public static readonly Color FondoContenido = Color.FromArgb(248, 250, 252);
    public static readonly Color SuperficieTarjeta = Color.White;
    public static readonly Color BordeSuave = Color.FromArgb(226, 232, 240);

    public static readonly Color CianAcento = Color.FromArgb(6, 182, 212);
    public static readonly Color CianPrimario = Color.FromArgb(2, 132, 199);
    public static readonly Color AmbarPrioridad = Color.FromArgb(245, 158, 11);
    public static readonly Color AmbarSuave = Color.FromArgb(254, 243, 199);
    public static readonly Color Esmeralda = Color.FromArgb(16, 185, 129);
    public static readonly Color Carmesi = Color.FromArgb(220, 38, 38);
    public static readonly Color Violeta = Color.FromArgb(124, 58, 237);
    public static readonly Color TextoPrincipal = Color.FromArgb(15, 23, 42);
    public static readonly Color TextoSecundario = Color.FromArgb(100, 116, 139);

    public static readonly Font FuenteTitulo = new("Segoe UI", 13F, FontStyle.Bold);
    public static readonly Font FuenteSubtitulo = new("Segoe UI", 10F, FontStyle.Bold);
    public static readonly Font FuenteNormal = new("Segoe UI", 9.5F, FontStyle.Regular);
    public static readonly Font FuentePequena = new("Segoe UI", 8.5F, FontStyle.Regular);
    public static readonly Font FuenteMono = new("Consolas", 9.5F, FontStyle.Regular);

    /// <summary>
    /// Color identificador de cada nivel de la red (forma y color distinguen los 4 tipos).
    /// </summary>
    public static Color ColorTipo(TipoNodo tipo) => tipo switch
    {
        TipoNodo.Almacen => NavyOscuro,
        TipoNodo.CentroClasificacion => Violeta,
        TipoNodo.CentroDistribucion => CianPrimario,
        TipoNodo.PuntoRecogida => AmbarPrioridad,
        _ => TextoSecundario
    };

    /// <summary>
    /// Aplica estilo legible a un <see cref="DataGridView"/> de solo lectura.
    /// </summary>
    public static void EstilizarGrid(DataGridView grid)
    {
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = BordeSuave;
        grid.EnableHeadersVisualStyles = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 28;

        grid.ColumnHeadersDefaultCellStyle.BackColor = PizarraMedio;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        grid.ColumnHeadersHeight = 34;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;

        grid.DefaultCellStyle.Font = FuentePequena;
        grid.DefaultCellStyle.ForeColor = TextoPrincipal;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254);
        grid.DefaultCellStyle.SelectionForeColor = NavyOscuro;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
    }

    /// <summary>
    /// Crea un botón plano que se ajusta a su texto (no se recorta al envolverse en paneles de flujo).
    /// </summary>
    public static Button CrearBoton(string texto, Color colorFondo, Color? colorTexto = null)
    {
        var boton = new Button
        {
            Text = texto,
            BackColor = colorFondo,
            ForeColor = colorTexto ?? Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            AutoSize = true,
            Margin = new Padding(0, 2, 8, 6),
            Padding = new Padding(8, 0, 8, 0),
            MinimumSize = new Size(0, 32)
        };
        boton.FlatAppearance.BorderSize = 0;
        return boton;
    }

    /// <summary>
    /// Crea una tarjeta con título superior y devuelve la raíz (para añadir al layout) y el cuerpo (para el contenido).
    /// El título ocupa una fila fija; el cuerpo ocupa el resto, así nunca se tapan ni se recortan.
    /// </summary>
    public static Panel CrearTarjeta(string titulo, out Panel cuerpo)
    {
        var raiz = new Panel
        {
            BackColor = SuperficieTarjeta,
            Padding = new Padding(1),
            Margin = new Padding(0)
        };
        raiz.Paint += (_, e) =>
        {
            using var pen = new Pen(BordeSuave, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, raiz.Width - 1, raiz.Height - 1);
        };

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = SuperficieTarjeta,
            Margin = new Padding(0),
            Padding = new Padding(10, 4, 10, 10)
        };
        tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var etiqueta = new Label
        {
            Text = titulo,
            Font = FuenteSubtitulo,
            ForeColor = NavyOscuro,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };

        cuerpo = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = SuperficieTarjeta,
            Margin = new Padding(0)
        };

        tabla.Controls.Add(etiqueta, 0, 0);
        tabla.Controls.Add(cuerpo, 0, 1);
        raiz.Controls.Add(tabla);
        return raiz;
    }

    /// <summary>
    /// Configura un módulo para que tenga desplazamiento automático y un tamaño mínimo de contenido:
    /// si la ventana es menor, aparecen barras de desplazamiento en lugar de recortar controles.
    /// </summary>
    public static void ConfigurarModulo(ScrollableControl modulo, Size minimo)
    {
        modulo.AutoScroll = true;
        modulo.AutoScrollMinSize = minimo;
    }

    /// <summary>
    /// Crea una etiqueta de estado con color y ajuste de texto.
    /// </summary>
    public static Label CrearEtiquetaEstado(string texto, Color color, Font? fuente = null) => new()
    {
        Text = texto,
        ForeColor = color,
        Font = fuente ?? FuenteNormal,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true
    };
}
