using System.Drawing;
using System.Windows.Forms;

namespace LogisticaRuteo.UI.Tema;

/// <summary>
/// Paleta de colores corporativa y utilidades de estilización para la interfaz WinForms.
/// </summary>
public static class TemaVisual
{
    public static readonly Color NavyOscuro = Color.FromArgb(15, 23, 42);       // #0F172A
    public static readonly Color PizarraMedio = Color.FromArgb(30, 41, 59);     // #1E293B
    public static readonly Color PizarraSuave = Color.FromArgb(51, 65, 85);     // #334155
    public static readonly Color FondoContenido = Color.FromArgb(248, 250, 252); // #F8FAFC
    public static readonly Color SuperficieTarjeta = Color.White;
    public static readonly Color BordeSuave = Color.FromArgb(226, 232, 240);    // #E2E8F0

    public static readonly Color CianAcento = Color.FromArgb(6, 182, 212);      // #06B6D4
    public static readonly Color CianPrimario = Color.FromArgb(2, 132, 199);    // #0284C7
    public static readonly Color AmbarPrioridad = Color.FromArgb(245, 158, 11); // #F59E0B
    public static readonly Color AmbarSuave = Color.FromArgb(254, 243, 199);    // #FEF3C7
    public static readonly Color Esmeralda = Color.FromArgb(16, 185, 129);      // #10B981
    public static readonly Color Carmesi = Color.FromArgb(220, 38, 38);         // #DC2626
    public static readonly Color TextoPrincipal = Color.FromArgb(15, 23, 42);
    public static readonly Color TextoSecundario = Color.FromArgb(100, 116, 139);

    public static readonly Font FuenteTitulo = new("Segoe UI", 14F, FontStyle.Bold);
    public static readonly Font FuenteSubtitulo = new("Segoe UI", 10.5F, FontStyle.Bold);
    public static readonly Font FuenteNormal = new("Segoe UI", 9.5F, FontStyle.Regular);
    public static readonly Font FuentePequena = new("Segoe UI", 8.5F, FontStyle.Regular);
    public static readonly Font FuenteMono = new("Consolas", 9.5F, FontStyle.Regular);

    /// <summary>
    /// Aplica estilo limpio y legible a un <see cref="DataGridView"/>.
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
    /// Crea un botón estilizado plano con paleta uniforme.
    /// </summary>
    public static Button CrearBoton(string texto, Color colorFondo, Color? colorTexto = null)
    {
        return new Button
        {
            Text = texto,
            BackColor = colorFondo,
            ForeColor = colorTexto ?? Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Height = 34,
            FlatAppearance = { BorderSize = 0 }
        };
    }

    /// <summary>
    /// Crea un panel tipo tarjeta con borde sutil y título superior.
    /// </summary>
    public static Panel CrearTarjeta(string? titulo = null)
    {
        var panel = new Panel
        {
            BackColor = SuperficieTarjeta,
            Padding = new Padding(12)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(BordeSuave, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };

        if (!string.IsNullOrWhiteSpace(titulo))
        {
            var lbl = new Label
            {
                Text = titulo,
                Font = FuenteSubtitulo,
                ForeColor = NavyOscuro,
                Dock = DockStyle.Top,
                Height = 26
            };
            panel.Controls.Add(lbl);
        }

        return panel;
    }
}
