using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Forms.Tema;
using LogisticaRuteo.Tests;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Módulo 6: ejecuta la suite integrada de pruebas (estructuras, grafos, ordenamiento, dominio y reglas
/// de logística) sin bloquear la interfaz y muestra en una tabla qué pruebas pasaron o fallaron.
/// </summary>
public sealed class ModuloPruebasControl : UserControl
{
    private Button _btnEjecutar = null!;
    private ProgressBar _pbProgreso = null!;
    private Label _lblResumen = null!;
    private DataGridView _gridResultados = null!;

    /// <summary>
    /// Construye la pestaña de pruebas del sistema.
    /// </summary>
    public ModuloPruebasControl()
    {
        BackColor = TemaVisual.FondoContenido;
        Dock = DockStyle.Fill;
        ConstruirInterfaz();
        TemaVisual.ConfigurarModulo(this, new Size(1100, 680));
    }

    private void ConstruirInterfaz()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(14) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel cardControl = TemaVisual.CrearTarjeta("Banco de pruebas integrado (sin dependencias externas)", out Panel cuerpoControl);
        cardControl.Dock = DockStyle.Fill;
        cardControl.Margin = new Padding(0, 0, 0, 10);

        var tblControl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 6, 0, 0) };
        _btnEjecutar = TemaVisual.CrearBoton("Ejecutar pruebas del sistema", TemaVisual.Esmeralda);
        _btnEjecutar.Click += async (_, _) => await EjecutarPruebasAsync();
        var lblAyuda = new Label
        {
            Text = "Valida estructuras propias, grafo y Dijkstra, ordenamiento, benchmark y las reglas de negocio de logística.",
            AutoSize = true,
            Font = TemaVisual.FuentePequena,
            ForeColor = TemaVisual.TextoSecundario,
            Margin = new Padding(6, 12, 0, 0)
        };
        flow.Controls.Add(_btnEjecutar);
        flow.Controls.Add(lblAyuda);

        _pbProgreso = new ProgressBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100 };

        _lblResumen = TemaVisual.CrearEtiquetaEstado(
            "Presione el botón para ejecutar la batería de pruebas.",
            TemaVisual.NavyOscuro,
            new Font("Segoe UI", 9.5F, FontStyle.Bold));

        tblControl.Controls.Add(flow, 0, 0);
        tblControl.Controls.Add(_pbProgreso, 0, 1);
        tblControl.Controls.Add(_lblResumen, 0, 2);
        cuerpoControl.Controls.Add(tblControl);

        Panel cardResultados = TemaVisual.CrearTarjeta("Resultados por prueba (aprobada / fallida)", out Panel cuerpoResultados);
        cardResultados.Dock = DockStyle.Fill;

        _gridResultados = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridResultados);
        _gridResultados.Columns.Add("Id", "Id");
        _gridResultados.Columns.Add("Categoria", "Categoría");
        _gridResultados.Columns.Add("Prueba", "Prueba");
        _gridResultados.Columns.Add("Resultado", "Resultado");
        _gridResultados.Columns.Add("Tiempo", "Tiempo (ms)");
        _gridResultados.Columns.Add("Detalle", "Detalle");
        _gridResultados.Columns["Id"]!.FillWeight = 40;
        _gridResultados.Columns["Categoria"]!.FillWeight = 90;
        _gridResultados.Columns["Prueba"]!.FillWeight = 260;
        _gridResultados.Columns["Resultado"]!.FillWeight = 80;
        _gridResultados.Columns["Tiempo"]!.FillWeight = 70;
        _gridResultados.Columns["Detalle"]!.FillWeight = 200;
        cuerpoResultados.Controls.Add(_gridResultados);

        layout.Controls.Add(cardControl, 0, 0);
        layout.Controls.Add(cardResultados, 0, 1);
        Controls.Add(layout);
    }

    private async Task EjecutarPruebasAsync()
    {
        _btnEjecutar.Enabled = false;
        _gridResultados.Rows.Clear();
        _pbProgreso.Value = 0;
        _lblResumen.ForeColor = TemaVisual.NavyOscuro;
        _lblResumen.Text = "Ejecutando pruebas...";

        var progreso = new Progress<(int Actual, int Total, string Nombre)>(p =>
        {
            _pbProgreso.Value = p.Total == 0 ? 0 : Math.Clamp((int)(p.Actual * 100.0 / p.Total), 0, 100);
            _lblResumen.Text = $"Ejecutando {Math.Min(p.Actual + 1, p.Total)} de {p.Total}: {p.Nombre}";
        });
        Action<int, int, string> callback = (actual, total, nombre) => ((IProgress<(int, int, string)>)progreso).Report((actual, total, nombre));

        try
        {
            ResultadoPrueba[] resultados = await Task.Run(() => SuitePruebasSistema.EjecutarTodas(callback));
            MostrarResultados(resultados);
        }
        catch (Exception ex)
        {
            _lblResumen.ForeColor = TemaVisual.Carmesi;
            _lblResumen.Text = $"La ejecución de pruebas falló: {ex.Message}";
        }
        finally
        {
            _btnEjecutar.Enabled = true;
        }
    }

    private void MostrarResultados(ResultadoPrueba[] resultados)
    {
        int aprobadas = 0;
        double tiempoTotal = 0;
        for (int i = 0; i < resultados.Length; i++)
        {
            ResultadoPrueba r = resultados[i];
            if (r.Aprobada)
                aprobadas++;
            tiempoTotal += r.TiempoMs;

            int fila = _gridResultados.Rows.Add(
                r.Id,
                r.Categoria,
                r.Nombre,
                r.Aprobada ? "APROBADA" : "FALLIDA",
                r.TiempoMs.ToString("F2"),
                r.Mensaje);

            _gridResultados.Rows[fila].DefaultCellStyle.BackColor = r.Aprobada
                ? Color.FromArgb(220, 252, 231)
                : Color.FromArgb(254, 226, 226);
            _gridResultados.Rows[fila].Cells["Resultado"].Style.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            _gridResultados.Rows[fila].Cells["Resultado"].Style.ForeColor = r.Aprobada ? Color.FromArgb(21, 128, 61) : TemaVisual.Carmesi;
        }

        bool todasOk = aprobadas == resultados.Length;
        _pbProgreso.Value = 100;
        _lblResumen.ForeColor = todasOk ? TemaVisual.Esmeralda : TemaVisual.Carmesi;
        _lblResumen.Text =
            $"{aprobadas} de {resultados.Length} pruebas aprobadas ({(resultados.Length == 0 ? 0 : aprobadas * 100.0 / resultados.Length):F0}%) · tiempo total {tiempoTotal:F0} ms";
    }
}
