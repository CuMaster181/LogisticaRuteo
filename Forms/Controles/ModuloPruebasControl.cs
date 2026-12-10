using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Forms.Tema;
using LogisticaRuteo.Tests;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Módulo 6: ejecuta la suite integrada de pruebas en tiempo real. Todas las filas aparecen como
/// "Pendiente"; cada caso pasa a "Ejecutando..." y, al terminar, se actualiza con APROBADA (verde),
/// FALLIDA (rojo) o ERROR con el mensaje exacto. Un cronómetro y una barra muestran el avance.
/// </summary>
public sealed class ModuloPruebasControl : UserControl
{
    private Button _btnEjecutar = null!;
    private ProgressBar _pbProgreso = null!;
    private Label _lblResumen = null!;
    private Label _lblCronometro = null!;
    private DataGridView _gridResultados = null!;
    private System.Windows.Forms.Timer _timerCronometro = null!;
    private readonly Stopwatch _cronometro = new();
    private int _completadas;
    private int _total;

    /// <summary>
    /// Construye la pestaña de pruebas del sistema y precarga la lista de casos como pendientes.
    /// </summary>
    public ModuloPruebasControl()
    {
        BackColor = TemaVisual.FondoContenido;
        Dock = DockStyle.Fill;
        ConstruirInterfaz();
        _timerCronometro = new System.Windows.Forms.Timer { Interval = 100 };
        _timerCronometro.Tick += (_, _) => ActualizarCronometro();
        PrecargarCasos();
        TemaVisual.ConfigurarModulo(this, new Size(1100, 680));
    }

    private void ConstruirInterfaz()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(14) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel cardControl = TemaVisual.CrearTarjeta("Banco de pruebas integrado (ejecución en tiempo real)", out Panel cuerpoControl);
        cardControl.Dock = DockStyle.Fill;
        cardControl.Margin = new Padding(0, 0, 0, 10);

        var tblControl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        tblControl.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 6, 0, 0) };
        _btnEjecutar = TemaVisual.CrearBoton("Ejecutar pruebas del sistema", TemaVisual.Esmeralda);
        _btnEjecutar.Click += async (_, _) => await EjecutarPruebasAsync();
        _lblCronometro = new Label
        {
            Text = "Tiempo transcurrido: 00:00.0",
            AutoSize = true,
            Font = new Font("Consolas", 10F, FontStyle.Bold),
            ForeColor = TemaVisual.CianPrimario,
            Margin = new Padding(12, 12, 0, 0)
        };
        flow.Controls.Add(_btnEjecutar);
        flow.Controls.Add(_lblCronometro);

        _pbProgreso = new ProgressBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100 };

        _lblResumen = TemaVisual.CrearEtiquetaEstado(
            "Presione el botón para ejecutar las pruebas. Cada caso se actualizará al terminar.",
            TemaVisual.NavyOscuro,
            new Font("Segoe UI", 9.5F, FontStyle.Bold));

        tblControl.Controls.Add(flow, 0, 0);
        tblControl.Controls.Add(_pbProgreso, 0, 1);
        tblControl.Controls.Add(_lblResumen, 0, 2);
        cuerpoControl.Controls.Add(tblControl);

        Panel cardResultados = TemaVisual.CrearTarjeta("Resultados por prueba (en vivo)", out Panel cuerpoResultados);
        cardResultados.Dock = DockStyle.Fill;

        _gridResultados = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridResultados);
        _gridResultados.Columns.Add("Id", "Id");
        _gridResultados.Columns.Add("Categoria", "Módulo / categoría");
        _gridResultados.Columns.Add("Prueba", "Prueba");
        _gridResultados.Columns.Add("Resultado", "Resultado");
        _gridResultados.Columns.Add("Tiempo", "Tiempo (ms)");
        _gridResultados.Columns.Add("Detalle", "Detalle / error");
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

    /// <summary>
    /// Muestra todos los casos como "Pendiente" antes de empezar, en el mismo orden de ejecución.
    /// </summary>
    private void PrecargarCasos()
    {
        _gridResultados.Rows.Clear();
        CasoPrueba[] casos = SuitePruebasSistema.ObtenerCasos();
        for (int i = 0; i < casos.Length; i++)
        {
            int fila = _gridResultados.Rows.Add(casos[i].Id, casos[i].Categoria, casos[i].Nombre, EstadoEjecucion.Pendiente, "—", string.Empty);
            _gridResultados.Rows[fila].Cells["Resultado"].Style.ForeColor = TemaVisual.TextoSecundario;
        }
        _total = casos.Length;
        _completadas = 0;
        _pbProgreso.Value = 0;
    }

    private async Task EjecutarPruebasAsync()
    {
        _btnEjecutar.Enabled = false;
        PrecargarCasos();
        _lblResumen.ForeColor = TemaVisual.NavyOscuro;
        _lblResumen.Text = $"Ejecutando {_total} pruebas...";

        _cronometro.Restart();
        _timerCronometro.Start();

        // Progress<T> se crea en el hilo de la interfaz: cada reporte llega a AplicarProgreso en el hilo de UI.
        var progreso = new Progress<ProgresoPrueba>(AplicarProgreso);

        try
        {
            ResultadoPrueba[] resultados = await Task.Run(() => SuitePruebasSistema.EjecutarTodas(progreso));
            MostrarResumen(resultados);
        }
        catch (Exception ex)
        {
            _lblResumen.ForeColor = TemaVisual.Carmesi;
            _lblResumen.Text = $"La ejecución de pruebas se interrumpió: {ex.Message}";
        }
        finally
        {
            _cronometro.Stop();
            _timerCronometro.Stop();
            ActualizarCronometro();
            _btnEjecutar.Enabled = true;
        }
    }

    /// <summary>
    /// Actualiza solo la fila del caso reportado, sin reconstruir la tabla.
    /// </summary>
    private void AplicarProgreso(ProgresoPrueba p)
    {
        if (p.Indice < 0 || p.Indice >= _gridResultados.Rows.Count)
            return;

        DataGridViewRow fila = _gridResultados.Rows[p.Indice];

        if (p.Estado == EstadoEjecucion.Ejecutando)
        {
            fila.Cells["Resultado"].Value = EstadoEjecucion.Ejecutando;
            fila.Cells["Resultado"].Style.ForeColor = TemaVisual.NavyOscuro;
            fila.DefaultCellStyle.BackColor = TemaVisual.AmbarSuave;
            _lblResumen.ForeColor = TemaVisual.NavyOscuro;
            _lblResumen.Text = $"Ejecutando {p.Id}: {fila.Cells["Prueba"].Value}";
            return;
        }

        if (p.Resultado is not { } r)
            return;

        bool aprobada = r.Aprobada;
        fila.Cells["Resultado"].Value = aprobada ? EstadoEjecucion.Aprobada : EstadoEjecucion.Fallida;
        fila.Cells["Resultado"].Style.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        fila.Cells["Resultado"].Style.ForeColor = aprobada ? Color.FromArgb(21, 128, 61) : TemaVisual.Carmesi;
        fila.Cells["Tiempo"].Value = r.TiempoMs.ToString("F3");
        fila.Cells["Detalle"].Value = r.Mensaje;
        fila.DefaultCellStyle.BackColor = aprobada ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);

        _completadas++;
        _pbProgreso.Value = _total == 0 ? 0 : Math.Clamp((int)(_completadas * 100.0 / _total), 0, 100);
    }

    private void MostrarResumen(ResultadoPrueba[] resultados)
    {
        int aprobadas = 0;
        double tiempoTotal = 0;
        for (int i = 0; i < resultados.Length; i++)
        {
            if (resultados[i].Aprobada)
                aprobadas++;
            tiempoTotal += resultados[i].TiempoMs;
        }

        bool todasOk = aprobadas == resultados.Length;
        _pbProgreso.Value = 100;
        _lblResumen.ForeColor = todasOk ? TemaVisual.Esmeralda : TemaVisual.Carmesi;
        _lblResumen.Text =
            $"{aprobadas} de {resultados.Length} pruebas aprobadas " +
            $"({(resultados.Length == 0 ? 0 : aprobadas * 100.0 / resultados.Length):F0}%) · tiempo de ejecución real {tiempoTotal:F1} ms";
    }

    private void ActualizarCronometro()
    {
        TimeSpan t = _cronometro.Elapsed;
        _lblCronometro.Text = $"Tiempo transcurrido: {(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 100}";
    }
}
