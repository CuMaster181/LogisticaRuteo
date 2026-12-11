using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Services.Servicios;
using LogisticaRuteo.Forms.Tema;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Módulo 3: Catálogo e Indexación de Paquetería con ABB y Tabla Hash,
/// comparativa de tiempos reales frente a Búsqueda Secuencial y recorridos del árbol.
/// </summary>
public sealed class ModuloCatalogoControl : UserControl
{
    private readonly ServicioCatalogoIndexacion _catalogo;
    private readonly ServicioAlmacenDespacho _almacen;

    private TextBox _txtBuscarGuia = null!;
    private Label _lblResultadoBusqueda = null!;
    private Label _lblTiemposComparativa = null!;
    private Label _lblStatsHash = null!;
    private Label _lblStatsAbb = null!;
    private DataGridView _gridCatalogo = null!;
    private DataGridView _gridRecorrido = null!;
    private ComboBox _cmbRecorrido = null!;

    /// <summary>
    /// Construye el módulo de catálogo (solo consulta; los paquetes se dan de alta desde recepción).
    /// </summary>
    public ModuloCatalogoControl(ServicioCatalogoIndexacion catalogo, ServicioAlmacenDespacho almacen)
    {
        _catalogo = catalogo;
        _almacen = almacen;
        BackColor = TemaVisual.FondoContenido;
        Dock = DockStyle.Fill;
        ConstruirInterfaz();
        TemaVisual.ConfigurarModulo(this, new Size(1120, 760));
        RefrescarDatos();
    }

    private void ConstruirInterfaz()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(14) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 170));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // 1. Búsqueda comparativa: el contenido se expande y, si hace falta, la tarjeta tiene scroll
        Panel cardBusqueda = TemaVisual.CrearTarjeta("Búsqueda comparativa por guía (Hash O(1) vs ABB O(log n) vs Secuencial O(n))", out Panel cuerpoBusqueda);
        cardBusqueda.Dock = DockStyle.Fill;
        cardBusqueda.Margin = new Padding(0, 0, 0, 10);
        cuerpoBusqueda.AutoScroll = true;

        var tblBusqueda = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 3 };
        tblBusqueda.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblBusqueda.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblBusqueda.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var filaBusqueda = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 4, 0, 4) };
        _txtBuscarGuia = new TextBox { Width = 200, Font = TemaVisual.FuenteNormal, Text = "GUIA-2026-0045", Margin = new Padding(0, 4, 8, 0) };
        Button btnComparar = TemaVisual.CrearBoton("Buscar y comparar", TemaVisual.CianPrimario);
        btnComparar.Click += (_, _) => EjecutarBusquedaComparativa();
        filaBusqueda.Controls.Add(_txtBuscarGuia);
        filaBusqueda.Controls.Add(btnComparar);

        _lblResultadoBusqueda = new Label
        {
            Text = "Ingrese una guía y presione 'Buscar y comparar' para medir ticks, milisegundos y comparaciones reales.",
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = TemaVisual.NavyOscuro,
            Margin = new Padding(0, 2, 0, 2)
        };
        _lblTiemposComparativa = new Label
        {
            Text = "Hash: - | ABB: - | Secuencial: -",
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Font = TemaVisual.FuenteMono,
            ForeColor = TemaVisual.CianPrimario,
            Margin = new Padding(0, 2, 0, 2)
        };

        tblBusqueda.Controls.Add(filaBusqueda, 0, 0);
        tblBusqueda.Controls.Add(_lblResultadoBusqueda, 0, 1);
        tblBusqueda.Controls.Add(_lblTiemposComparativa, 0, 2);
        cuerpoBusqueda.Controls.Add(tblBusqueda);

        // 2. Estadísticas de hash y ABB (con scroll si el texto crece)
        var tblStats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        tblStats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        tblStats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        tblStats.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel cardHash = TemaVisual.CrearTarjeta("Estadísticas de dispersión (tabla hash con encadenamiento)", out Panel cuerpoHash);
        cardHash.Dock = DockStyle.Fill;
        cardHash.Margin = new Padding(0, 0, 10, 0);
        cuerpoHash.AutoScroll = true;
        _lblStatsHash = new Label { AutoSize = true, Font = TemaVisual.FuenteNormal, ForeColor = TemaVisual.TextoPrincipal, Location = new Point(0, 0) };
        cuerpoHash.Controls.Add(_lblStatsHash);

        Panel cardAbb = TemaVisual.CrearTarjeta("Estadísticas del árbol binario de búsqueda (ABB)", out Panel cuerpoAbb);
        cardAbb.Dock = DockStyle.Fill;
        cuerpoAbb.AutoScroll = true;
        _lblStatsAbb = new Label { AutoSize = true, Font = TemaVisual.FuenteNormal, ForeColor = TemaVisual.TextoPrincipal, Location = new Point(0, 0) };
        cuerpoAbb.Controls.Add(_lblStatsAbb);

        tblStats.Controls.Add(cardHash, 0, 0);
        tblStats.Controls.Add(cardAbb, 1, 0);

        // 3. Catálogo completo y recorridos del ABB
        var tblTablas = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        tblTablas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        tblTablas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        tblTablas.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel cardCat = TemaVisual.CrearTarjeta("Catálogo indexado (doble clic para seleccionar la guía)", out Panel cuerpoCat);
        cardCat.Dock = DockStyle.Fill;
        cardCat.Margin = new Padding(0, 0, 10, 0);
        _gridCatalogo = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridCatalogo);
        _gridCatalogo.Columns.Add("Guia", "Número guía");
        _gridCatalogo.Columns.Add("Servicio", "Servicio");
        _gridCatalogo.Columns.Add("Peso", "Peso (kg)");
        _gridCatalogo.Columns.Add("CP", "C.P.");
        _gridCatalogo.Columns.Add("Descripcion", "Descripción");
        _gridCatalogo.Columns.Add("Estado", "Estado actual");
        _gridCatalogo.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                _txtBuscarGuia.Text = _gridCatalogo.Rows[e.RowIndex].Cells[0].Value?.ToString() ?? string.Empty;
        };
        cuerpoCat.Controls.Add(_gridCatalogo);

        Panel cardRec = TemaVisual.CrearTarjeta("Recorridos del ABB", out Panel cuerpoRec);
        cardRec.Dock = DockStyle.Fill;
        var tblRec = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        tblRec.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        tblRec.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _gridRecorrido = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridRecorrido);
        _gridRecorrido.Columns.Add("Pos", "#");
        _gridRecorrido.Columns.Add("Guia", "Guía");
        _gridRecorrido.Columns.Add("Servicio", "Servicio");
        _gridRecorrido.Columns.Add("Peso", "Peso");
        _gridRecorrido.Columns["Pos"]!.FillWeight = 40;

        _cmbRecorrido = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbRecorrido.Items.Add("InOrden (ordenado por guía)");
        _cmbRecorrido.Items.Add("PreOrden (raíz-izq-der)");
        _cmbRecorrido.Items.Add("PostOrden (izq-der-raíz)");
        _cmbRecorrido.SelectedIndex = 0;
        _cmbRecorrido.SelectedIndexChanged += (_, _) => ActualizarRecorridoAbb();

        tblRec.Controls.Add(_cmbRecorrido, 0, 0);
        tblRec.Controls.Add(_gridRecorrido, 0, 1);
        cuerpoRec.Controls.Add(tblRec);

        tblTablas.Controls.Add(cardCat, 0, 0);
        tblTablas.Controls.Add(cardRec, 1, 0);

        layout.Controls.Add(cardBusqueda, 0, 0);
        layout.Controls.Add(tblStats, 0, 1);
        layout.Controls.Add(tblTablas, 0, 2);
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

    /// <summary>
    /// Estado operativo actual del paquete, a partir de su pedido (o "Solo en catálogo" si no tiene pedido).
    /// </summary>
    private static string EstadoDe(string numeroGuia, Pedido[] pedidos)
    {
        for (int i = 0; i < pedidos.Length; i++)
        {
            Pedido p = pedidos[i];
            if (!string.Equals(p.Paquete.NumeroGuia, numeroGuia, StringComparison.OrdinalIgnoreCase))
                continue;
            return p.Estado switch
            {
                EstadoPedido.Entregado => $"Entregado ({p.VehiculoAsignadoId})",
                EstadoPedido.AsignadoAVehiculo => $"En camión {p.VehiculoAsignadoId}",
                EstadoPedido.EnColaDespacho => "En cola de prioridad",
                EstadoPedido.EnRecepcion => "En buffer de recepción",
                _ => p.Estado.ToString()
            };
        }
        return "Solo en catálogo";
    }

    public void RefrescarDatos()
    {
        _gridCatalogo.Rows.Clear();
        Pedido[] pedidos = _almacen.ObtenerTodosLosPedidos();
        foreach (Paquete p in _catalogo.ObtenerTodos())
        {
            _gridCatalogo.Rows.Add(p.NumeroGuia, p.Servicio.ToString(), p.PesoKg.ToString("F2"),
                p.CodigoPostal.ToString("D5"), p.Descripcion, EstadoDe(p.NumeroGuia, pedidos));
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
