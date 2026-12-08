using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Services.Servicios;
using LogisticaRuteo.UI.Tema;

namespace LogisticaRuteo.UI.Controles;

/// <summary>
/// Módulo 3: Catálogo e Indexación de Paquetería con ABB y Tabla Hash,
/// comparativa de tiempos reales frente a Búsqueda Secuencial y recorridos del árbol.
/// </summary>
public sealed class ModuloCatalogoControl : UserControl
{
    private readonly ServicioCatalogoIndexacion _catalogo;

    private TextBox _txtBuscarGuia = null!;
    private Label _lblResultadoBusqueda = null!;
    private Label _lblTiemposComparativa = null!;
    private Label _lblStatsHash = null!;
    private Label _lblStatsAbb = null!;
    private DataGridView _gridCatalogo = null!;
    private DataGridView _gridRecorrido = null!;
    private ComboBox _cmbRecorrido = null!;

    private TextBox _txtNuevaGuia = null!;
    private NumericUpDown _numPeso = null!;
    private NumericUpDown _numCp = null!;
    private ComboBox _cmbServicio = null!;

    /// <summary>
    /// Inicializa el módulo de catálogo e indexación.
    /// </summary>
    public ModuloCatalogoControl(ServicioCatalogoIndexacion catalogo)
    {
        _catalogo = catalogo;
        BackColor = TemaVisual.FondoContenido;
        Dock = DockStyle.Fill;
        Padding = new Padding(14);
        ConstruirInterfaz();
        RefrescarDatos();
    }

    private void ConstruirInterfaz()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 138));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // 1. Buscador e inserción/eliminación rápida
        Panel cardBusqueda = TemaVisual.CrearTarjeta("Búsqueda Instantánea y Comparativa (Tabla Hash O(1) vs ABB O(log n) vs Secuencial O(n))");
        cardBusqueda.Dock = DockStyle.Fill;
        cardBusqueda.Margin = new Padding(0, 0, 0, 10);

        var filaBusqueda = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(0, 4, 0, 0) };
        _txtBuscarGuia = new TextBox { Width = 210, Font = TemaVisual.FuenteNormal, Text = "GUIA-2026-0045" };

        Button btnComparar = TemaVisual.CrearBoton("Buscar y Comparar (Hash/ABB/Secuencial)", TemaVisual.CianPrimario);
        btnComparar.Width = 285;
        btnComparar.Click += (_, _) => EjecutarBusquedaComparativa();

        Button btnEliminar = TemaVisual.CrearBoton("Eliminar Guía", TemaVisual.Carmesi);
        btnEliminar.Width = 120;
        btnEliminar.Click += (_, _) => EliminarGuia();

        _txtNuevaGuia = new TextBox { Width = 140, PlaceholderText = "Nueva guía..." };
        _numPeso = new NumericUpDown { Width = 70, DecimalPlaces = 1, Minimum = 0.5M, Maximum = 500, Value = 10 };
        _numCp = new NumericUpDown { Width = 75, Minimum = 10000, Maximum = 99999, Value = 76000 };
        _cmbServicio = new ComboBox { Width = 95, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbServicio.Items.AddRange([TipoServicio.Express, TipoServicio.Estandar]);
        _cmbServicio.SelectedIndex = 0;

        Button btnInsertar = TemaVisual.CrearBoton("+ Indexar", TemaVisual.Esmeralda);
        btnInsertar.Width = 90;
        btnInsertar.Click += (_, _) => IndexarNuevaGuia();

        filaBusqueda.Controls.AddRange([_txtBuscarGuia, btnComparar, btnEliminar, new Label { Text = "  |  Alta directa:", AutoSize = true, Margin = new Padding(6, 9, 4, 0) }, _txtNuevaGuia, _numPeso, _numCp, _cmbServicio, btnInsertar]);

        _lblResultadoBusqueda = new Label
        {
            Text = "Ingrese una guía y presione Buscar para medir ticks, milisegundos y comparaciones reales.",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = TemaVisual.NavyOscuro,
            Dock = DockStyle.Top,
            Height = 26
        };

        _lblTiemposComparativa = new Label
        {
            Text = "Hash: - | ABB: - | Secuencial: -",
            Font = TemaVisual.FuenteMono,
            ForeColor = TemaVisual.CianPrimario,
            Dock = DockStyle.Fill
        };

        cardBusqueda.Controls.Add(_lblTiemposComparativa);
        cardBusqueda.Controls.Add(_lblResultadoBusqueda);
        cardBusqueda.Controls.Add(filaBusqueda);
        _lblTiemposComparativa.BringToFront();

        // 2. Estadísticas de Hash y ABB
        var splitStats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
        splitStats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        splitStats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        Panel cardHash = TemaVisual.CrearTarjeta("Estadísticas de Dispersión (TablaHash con Encadenamiento)");
        cardHash.Dock = DockStyle.Fill;
        cardHash.Margin = new Padding(0, 0, 10, 0);
        _lblStatsHash = new Label { Dock = DockStyle.Fill, Font = TemaVisual.FuenteNormal, ForeColor = TemaVisual.TextoPrincipal };
        cardHash.Controls.Add(_lblStatsHash);
        _lblStatsHash.BringToFront();

        Panel cardAbb = TemaVisual.CrearTarjeta("Estadísticas del Árbol Binario de Búsqueda (ABB)");
        cardAbb.Dock = DockStyle.Fill;
        _lblStatsAbb = new Label { Dock = DockStyle.Fill, Font = TemaVisual.FuenteNormal, ForeColor = TemaVisual.TextoPrincipal };
        cardAbb.Controls.Add(_lblStatsAbb);
        _lblStatsAbb.BringToFront();

        splitStats.Controls.Add(cardHash, 0, 0);
        splitStats.Controls.Add(cardAbb, 1, 0);

        // 3. Tablas Inferiores: Catálogo Completo vs Recorrido del ABB
        var splitTablas = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        splitTablas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        splitTablas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        Panel cardCat = TemaVisual.CrearTarjeta("Catálogo Indexado (Doble clic para seleccionar guía)");
        cardCat.Dock = DockStyle.Fill;
        cardCat.Margin = new Padding(0, 0, 10, 0);
        _gridCatalogo = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridCatalogo);
        _gridCatalogo.Columns.Add("Guia", "Número Guía");
        _gridCatalogo.Columns.Add("Servicio", "Servicio");
        _gridCatalogo.Columns.Add("Peso", "Peso (kg)");
        _gridCatalogo.Columns.Add("CP", "C.P.");
        _gridCatalogo.Columns.Add("Descripcion", "Descripción");
        _gridCatalogo.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                _txtBuscarGuia.Text = _gridCatalogo.Rows[e.RowIndex].Cells[0].Value?.ToString() ?? "";
        };
        cardCat.Controls.Add(_gridCatalogo);
        _gridCatalogo.BringToFront();

        Panel cardRec = TemaVisual.CrearTarjeta("Recorridos del ABB");
        cardRec.Dock = DockStyle.Fill;
        _cmbRecorrido = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbRecorrido.Items.AddRange(["InOrden (Ordenado por Guía)", "PreOrden (Raíz-Izq-Der)", "PostOrden (Izq-Der-Raíz)"]);
        _cmbRecorrido.SelectedIndex = 0;
        _cmbRecorrido.SelectedIndexChanged += (_, _) => ActualizarRecorridoAbb();

        _gridRecorrido = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridRecorrido);
        _gridRecorrido.Columns.Add("Pos", "#");
        _gridRecorrido.Columns.Add("Guia", "Guía");
        _gridRecorrido.Columns.Add("Servicio", "Servicio");
        _gridRecorrido.Columns.Add("Peso", "Peso");
        _gridRecorrido.Columns["Pos"]!.Width = 45;

        cardRec.Controls.Add(_gridRecorrido);
        cardRec.Controls.Add(_cmbRecorrido);
        _gridRecorrido.BringToFront();

        splitTablas.Controls.Add(cardCat, 0, 0);
        splitTablas.Controls.Add(cardRec, 1, 0);

        layout.Controls.Add(cardBusqueda, 0, 0);
        layout.Controls.Add(splitStats, 0, 1);
        layout.Controls.Add(splitTablas, 0, 2);
        Controls.Add(layout);
    }

    private void EjecutarBusquedaComparativa()
    {
        try
        {
            ResultadoBusquedaComparativa res = _catalogo.CompararRendimientoBusqueda(_txtBuscarGuia.Text);
            if (res.PaqueteEncontrado is not null)
            {
                _lblResultadoBusqueda.ForeColor = TemaVisual.Esmeralda;
                _lblResultadoBusqueda.Text = $"LOCALIZADO: {res.PaqueteEncontrado}";
            }
            else
            {
                _lblResultadoBusqueda.ForeColor = TemaVisual.Carmesi;
                _lblResultadoBusqueda.Text = $"Guía '{res.NumeroGuia}' NO localizada en el catálogo.";
            }

            _lblTiemposComparativa.Text =
                $"Tabla Hash: {res.TiempoHashMs:F4} ms ({res.TicksHash} ticks, {res.ComparacionesHash} cmp)  |  " +
                $"ABB: {res.TiempoAbbMs:F4} ms ({res.TicksAbb} ticks, {res.ComparacionesAbb} cmp)  |  " +
                $"Secuencial: {res.TiempoSecuencialMs:F4} ms ({res.TicksSecuencial} ticks, {res.ComparacionesSecuencial} cmp)";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Búsqueda", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void IndexarNuevaGuia()
    {
        try
        {
            string guia = string.IsNullOrWhiteSpace(_txtNuevaGuia.Text)
                ? $"GUIA-CAT-{Random.Shared.Next(100, 999)}"
                : _txtNuevaGuia.Text;

            var pkg = new Paquete(
                guia,
                (double)_numPeso.Value,
                0.2,
                (int)_numCp.Value,
                (TipoServicio)(_cmbServicio.SelectedItem ?? TipoServicio.Express),
                4,
                "Indexado desde Módulo Catálogo",
                "DOM-01");

            _catalogo.IndexarPaquete(pkg, lanzarSiDuplicado: true);
            _txtNuevaGuia.Clear();
            _txtBuscarGuia.Text = pkg.NumeroGuia;
            RefrescarDatos();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Indexación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EliminarGuia()
    {
        string guia = _txtBuscarGuia.Text;
        if (_catalogo.EliminarPaquete(guia))
        {
            RefrescarDatos();
            MessageBox.Show($"Guía '{guia}' eliminada del ABB, Tabla Hash y catálogo.", "Eliminación", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show($"No se encontró la guía '{guia}' para eliminar.", "No Encontrada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Refresca catálogo, estadísticas de Hash/ABB y recorrido actual.
    /// </summary>
    public void RefrescarDatos()
    {
        _gridCatalogo.Rows.Clear();
        foreach (Paquete p in _catalogo.ObtenerTodos())
        {
            _gridCatalogo.Rows.Add(p.NumeroGuia, p.Servicio.ToString(), p.PesoKg.ToString("F2"), p.CodigoPostal.ToString("D5"), p.Descripcion);
        }

        EstadisticasHash h = _catalogo.ObtenerEstadisticasHash();
        _lblStatsHash.Text =
            $"Elementos: {h.CantidadElementos} | Cubetas (primo): {h.CapacidadCubetas} | Ocupadas: {h.CubetasOcupadas}\n" +
            $"Factor de Carga: {h.FactorCarga:F3} (umbral 0.75) | Colisiones Totales: {h.ColisionesTotales} | Máx. Cadena: {h.LongitudMaximaCubeta} | Rehashings: {h.TotalRehashings}";

        int altura = _catalogo.ObtenerAlturaAbb();
        double logTeorico = h.CantidadElementos > 0 ? Math.Log2(h.CantidadElementos) : 0;
        _lblStatsAbb.Text =
            $"Nodos en ABB: {h.CantidadElementos}\n" +
            $"Altura actual: {altura} niveles (Óptimo teórico log2(n) ≈ {logTeorico:F1})";

        ActualizarRecorridoAbb();
    }

    private void ActualizarRecorridoAbb()
    {
        _gridRecorrido.Rows.Clear();
        Paquete[] lista = _cmbRecorrido.SelectedIndex switch
        {
            1 => _catalogo.ObtenerRecorridoPreOrden(),
            2 => _catalogo.ObtenerRecorridoPostOrden(),
            _ => _catalogo.ObtenerRecorridoInOrden()
        };

        for (int i = 0; i < lista.Length; i++)
        {
            _gridRecorrido.Rows.Add(i + 1, lista[i].NumeroGuia, lista[i].Servicio.ToString(), lista[i].PesoKg.ToString("F2"));
        }
    }
}
