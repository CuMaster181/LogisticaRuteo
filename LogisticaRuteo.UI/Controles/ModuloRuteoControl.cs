using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Services.Servicios;
using LogisticaRuteo.UI.Tema;

namespace LogisticaRuteo.UI.Controles;

/// <summary>
/// Módulo 4: Red Logística y Ruteo Óptimo mediante Grafo Ponderado, Algoritmo de Dijkstra,
/// Reconstrucción Recursiva de Hoja de Ruta y Lienzo Gráfico GDI+ con DoubleBuffering.
/// </summary>
public sealed class ModuloRuteoControl : UserControl
{
    private readonly ServicioRuteoLogistico _ruteo;
    private readonly Action _notificarCambioGlobal;

    private LienzoGrafoPanel _lienzo = null!;
    private ComboBox _cmbOrigen = null!;
    private ComboBox _cmbDestino = null!;
    private Label _lblResumenRuta = null!;
    private TextBox _txtHojaRuta = null!;
    private DataGridView _gridTrazaDijkstra = null!;
    private DataGridView _gridMatriz = null!;

    // Controles para agregar nodos y aristas desde UI
    private TextBox _txtNuevoNodoId = null!;
    private TextBox _txtNuevoNodoNombre = null!;
    private ComboBox _cmbTipoNodo = null!;
    private ComboBox _cmbAristaOrigen = null!;
    private ComboBox _cmbAristaDestino = null!;
    private NumericUpDown _numDistanciaArista = null!;

    private RutaEntrega? _rutaActual;

    /// <summary>
    /// Inicializa el módulo de ruteo gráfico y algorítmico.
    /// </summary>
    public ModuloRuteoControl(ServicioRuteoLogistico ruteo, Action notificarCambioGlobal)
    {
        _ruteo = ruteo;
        _notificarCambioGlobal = notificarCambioGlobal;

        BackColor = TemaVisual.FondoContenido;
        Dock = DockStyle.Fill;
        Padding = new Padding(14);
        ConstruirInterfaz();
        RefrescarDatos();
    }

    private void ConstruirInterfaz()
    {
        var layoutPrincipal = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layoutPrincipal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        layoutPrincipal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        // Columna Izquierda: Selector de Ruta + Lienzo GDI+ + Edición de Red
        var layoutIzq = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0, 0, 10, 0)
        };
        layoutIzq.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        layoutIzq.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layoutIzq.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));

        Panel cardCalculo = TemaVisual.CrearTarjeta("Cálculo de Ruta Óptima (Dijkstra + Reconstrucción Recursiva)");
        cardCalculo.Dock = DockStyle.Fill;
        cardCalculo.Margin = new Padding(0, 0, 0, 8);

        var filaCalc = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0) };
        _cmbOrigen = new ComboBox { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbDestino = new ComboBox { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList };
        Button btnCalcular = TemaVisual.CrearBoton("Calcular Ruta Óptima", TemaVisual.CianPrimario);
        btnCalcular.Width = 170;
        btnCalcular.Click += (_, _) => CalcularRuta();

        filaCalc.Controls.Add(new Label { Text = "Origen:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        filaCalc.Controls.Add(_cmbOrigen);
        filaCalc.Controls.Add(new Label { Text = "Destino:", AutoSize = true, Margin = new Padding(8, 7, 4, 0) });
        filaCalc.Controls.Add(_cmbDestino);
        filaCalc.Controls.Add(btnCalcular);
        cardCalculo.Controls.Add(filaCalc);
        filaCalc.BringToFront();

        Panel cardLienzo = TemaVisual.CrearTarjeta("Topología de Red Logística (GDI+ Interactivo)");
        cardLienzo.Dock = DockStyle.Fill;
        cardLienzo.Margin = new Padding(0, 0, 0, 8);
        _lienzo = new LienzoGrafoPanel(_ruteo) { Dock = DockStyle.Fill };
        cardLienzo.Controls.Add(_lienzo);
        _lienzo.BringToFront();

        Panel cardEdicion = TemaVisual.CrearTarjeta("Ampliar Topología (Nodos / Aristas y Prueba de Nodos Desconectados)");
        cardEdicion.Dock = DockStyle.Fill;

        var tblEdicion = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 2 };
        tblEdicion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        tblEdicion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
        tblEdicion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        tblEdicion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
        tblEdicion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));

        _txtNuevoNodoId = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "ID (ej. DOM-05)" };
        _txtNuevoNodoNombre = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Nombre nodo" };
        _cmbTipoNodo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbTipoNodo.Items.AddRange([TipoNodo.AlmacenCentral, TipoNodo.CentroAcopio, TipoNodo.DomicilioEntrega]);
        _cmbTipoNodo.SelectedIndex = 2;
        Button btnAddNodo = TemaVisual.CrearBoton("+ Nodo", TemaVisual.Esmeralda);
        btnAddNodo.Dock = DockStyle.Fill;
        btnAddNodo.Click += (_, _) => AgregarNodo();

        _cmbAristaOrigen = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbAristaDestino = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _numDistanciaArista = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1, Maximum = 5000, Value = 65 };
        Button btnAddArista = TemaVisual.CrearBoton("+ Arista (km)", TemaVisual.PizarraMedio);
        btnAddArista.Dock = DockStyle.Fill;
        btnAddArista.Click += (_, _) => AgregarArista();

        tblEdicion.Controls.Add(_txtNuevoNodoId, 0, 0);
        tblEdicion.Controls.Add(_txtNuevoNodoNombre, 1, 0);
        tblEdicion.Controls.Add(_cmbTipoNodo, 2, 0);
        tblEdicion.Controls.Add(new Label { Text = "Sin aristas = aislado", Font = TemaVisual.FuentePequena, ForeColor = TemaVisual.TextoSecundario, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Fill }, 3, 0);
        tblEdicion.Controls.Add(btnAddNodo, 4, 0);

        tblEdicion.Controls.Add(_cmbAristaOrigen, 0, 1);
        tblEdicion.Controls.Add(_cmbAristaDestino, 1, 1);
        tblEdicion.Controls.Add(new Label { Text = "Distancia (km):", Font = TemaVisual.FuentePequena, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 2, 1);
        tblEdicion.Controls.Add(_numDistanciaArista, 3, 1);
        tblEdicion.Controls.Add(btnAddArista, 4, 1);
        cardEdicion.Controls.Add(tblEdicion);
        tblEdicion.BringToFront();

        layoutIzq.Controls.Add(cardCalculo, 0, 0);
        layoutIzq.Controls.Add(cardLienzo, 0, 1);
        layoutIzq.Controls.Add(cardEdicion, 0, 2);

        // Columna Derecha: Resultado + Pestañas (Hoja de Ruta, Traza Dijkstra, Matriz de Adyacencia)
        Panel cardResultados = TemaVisual.CrearTarjeta("Hoja de Ruta, Traza de Dijkstra y Matriz de Adyacencia");
        cardResultados.Dock = DockStyle.Fill;

        _lblResumenRuta = new Label
        {
            Text = "Seleccione origen y destino y presione 'Calcular Ruta Óptima'.",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = TemaVisual.CianPrimario,
            Dock = DockStyle.Top,
            Height = 32
        };

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = TemaVisual.FuenteNormal };

        var tabHoja = new TabPage("Hoja de Ruta Recursiva");
        _txtHojaRuta = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = TemaVisual.FuenteMono,
            BackColor = Color.White
        };
        tabHoja.Controls.Add(_txtHojaRuta);

        var tabTraza = new TabPage("Traza Dijkstra (Paso a Paso)");
        _gridTrazaDijkstra = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridTrazaDijkstra);
        _gridTrazaDijkstra.Columns.Add("Iter", "Iter.");
        _gridTrazaDijkstra.Columns.Add("Nodo", "Nodo Actual");
        _gridTrazaDijkstra.Columns.Add("Dist", "Dist. Acum (km)");
        _gridTrazaDijkstra.Columns.Add("Visitados", "Visitados");
        _gridTrazaDijkstra.Columns.Add("Distancias", "Vector Distancias");
        _gridTrazaDijkstra.Columns["Iter"]!.Width = 45;
        _gridTrazaDijkstra.Columns["Dist"]!.Width = 90;
        tabTraza.Controls.Add(_gridTrazaDijkstra);

        var tabMatriz = new TabPage("Matriz de Adyacencia");
        _gridMatriz = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridMatriz);
        _gridMatriz.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        tabMatriz.Controls.Add(_gridMatriz);

        tabs.TabPages.AddRange([tabHoja, tabTraza, tabMatriz]);

        cardResultados.Controls.Add(tabs);
        cardResultados.Controls.Add(_lblResumenRuta);
        tabs.BringToFront();

        layoutPrincipal.Controls.Add(layoutIzq, 0, 0);
        layoutPrincipal.Controls.Add(cardResultados, 1, 0);
        Controls.Add(layoutPrincipal);
    }

    private void CalcularRuta()
    {
        try
        {
            if (_cmbOrigen.SelectedItem is not NodoDistribucion origen || _cmbDestino.SelectedItem is not NodoDistribucion destino)
                return;

            _rutaActual = _ruteo.CalcularRutaOptima(origen.Id, destino.Id);
            _lienzo.EstablecerRuta(_rutaActual);

            _lblResumenRuta.ForeColor = _rutaActual.ExisteRuta ? TemaVisual.Esmeralda : TemaVisual.Carmesi;
            _lblResumenRuta.Text = _rutaActual.Mensaje;
            _txtHojaRuta.Text = _rutaActual.HojaDeRutaTexto;

            _gridTrazaDijkstra.Rows.Clear();
            foreach (PasoDijkstra paso in _rutaActual.PasosDijkstra)
            {
                _gridTrazaDijkstra.Rows.Add(
                    paso.Iteracion,
                    $"{paso.NodoActualId} ({paso.NodoActualNombre})",
                    paso.DistanciaAcumulada.ToString("F1"),
                    paso.NodosVisitadosResumen,
                    paso.DistanciasResumen);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error en Cálculo de Ruta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void AgregarNodo()
    {
        try
        {
            string id = string.IsNullOrWhiteSpace(_txtNuevoNodoId.Text)
                ? $"DOM-{_ruteo.Grafo.CantidadNodos + 1:D2}"
                : _txtNuevoNodoId.Text;
            string nombre = string.IsNullOrWhiteSpace(_txtNuevoNodoNombre.Text)
                ? $"Punto Logístico {id}"
                : _txtNuevoNodoNombre.Text;
            var tipo = (TipoNodo)(_cmbTipoNodo.SelectedItem ?? TipoNodo.DomicilioEntrega);

            float x = 0.15f + (float)(Random.Shared.NextDouble() * 0.75);
            float y = 0.15f + (float)(Random.Shared.NextDouble() * 0.72);
            _ruteo.AgregarNodo(new NodoDistribucion(id, nombre, tipo, x, y, "Agregado en sesión"));

            _txtNuevoNodoId.Clear();
            _txtNuevoNodoNombre.Clear();
            _notificarCambioGlobal();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Agregar Nodo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void AgregarArista()
    {
        try
        {
            if (_cmbAristaOrigen.SelectedItem is not NodoDistribucion u || _cmbAristaDestino.SelectedItem is not NodoDistribucion v)
                return;

            _ruteo.AgregarArista(new AristaVial(u.Id, v.Id, (double)_numDistanciaArista.Value));
            RefrescarDatos();
            CalcularRuta();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Agregar Arista", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Refresca los selectores de nodos, la matriz de adyacencia y el lienzo gráfico.
    /// </summary>
    public void RefrescarDatos()
    {
        NodoDistribucion[] nodos = _ruteo.Grafo.ObtenerNodos();
        string? origSel = (_cmbOrigen.SelectedItem as NodoDistribucion)?.Id;
        string? destSel = (_cmbDestino.SelectedItem as NodoDistribucion)?.Id;

        _cmbOrigen.Items.Clear();
        _cmbDestino.Items.Clear();
        _cmbAristaOrigen.Items.Clear();
        _cmbAristaDestino.Items.Clear();

        foreach (NodoDistribucion n in nodos)
        {
            _cmbOrigen.Items.Add(n);
            _cmbDestino.Items.Add(n);
            _cmbAristaOrigen.Items.Add(n);
            _cmbAristaDestino.Items.Add(n);
        }

        if (nodos.Length > 0)
        {
            _cmbOrigen.SelectedIndex = EncontrarIndiceCombo(_cmbOrigen, origSel, 0);
            _cmbDestino.SelectedIndex = EncontrarIndiceCombo(_cmbDestino, destSel, Math.Min(nodos.Length - 1, 8));
            _cmbAristaOrigen.SelectedIndex = 0;
            _cmbAristaDestino.SelectedIndex = Math.Min(nodos.Length - 1, 1);
        }

        ActualizarMatrizAdyacencia();
        _lienzo.Invalidate();
    }

    private void ActualizarMatrizAdyacencia()
    {
        double[,] matriz = _ruteo.Grafo.ObtenerMatrizAdyacencia(out string[] headers);
        _gridMatriz.Columns.Clear();
        _gridMatriz.Rows.Clear();

        _gridMatriz.Columns.Add("Nodo", "De \\ A");
        for (int i = 0; i < headers.Length; i++)
            _gridMatriz.Columns.Add($"C{i}", headers[i]);

        for (int i = 0; i < headers.Length; i++)
        {
            var fila = new object[headers.Length + 1];
            fila[0] = headers[i];
            for (int j = 0; j < headers.Length; j++)
                fila[j + 1] = double.IsPositiveInfinity(matriz[i, j]) ? "∞" : matriz[i, j].ToString("F0");
            _gridMatriz.Rows.Add(fila);
        }
    }

    private static int EncontrarIndiceCombo(ComboBox cmb, string? idBuscado, int defecto)
    {
        if (!string.IsNullOrEmpty(idBuscado))
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (cmb.Items[i] is NodoDistribucion n && n.Id == idBuscado)
                    return i;
            }
        }
        return defecto;
    }

    /// <summary>
    /// Lienzo GDI+ con doble búfer para renderizar vértices por forma/color, pesos de aristas y ruta óptima.
    /// </summary>
    private sealed class LienzoGrafoPanel : Panel
    {
        private readonly ServicioRuteoLogistico _ruteo;
        private RutaEntrega? _rutaResaltada;

        public LienzoGrafoPanel(ServicioRuteoLogistico ruteo)
        {
            _ruteo = ruteo;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(241, 245, 249);
            Resize += (_, _) => Invalidate();
        }

        public void EstablecerRuta(RutaEntrega? ruta)
        {
            _rutaResaltada = ruta;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int margenX = 48;
            int margenY = 36;
            int anchoUtil = Math.Max(100, Width - (margenX * 2));
            int altoUtil = Math.Max(100, Height - (margenY * 2) - 24);

            NodoDistribucion[] nodos = _ruteo.Grafo.ObtenerNodos();
            AristaVial[] aristas = _ruteo.Grafo.ObtenerTodasLasAristas();

            // 1. Dibujar todas las aristas base
            using var penBase = new Pen(Color.FromArgb(148, 163, 184), 2F);
            using var brushPeso = new SolidBrush(Color.FromArgb(51, 65, 85));
            using var brushFondoPeso = new SolidBrush(Color.FromArgb(230, 255, 255, 255));
            using var fontPeso = new Font("Segoe UI", 8F, FontStyle.Bold);

            for (int i = 0; i < aristas.Length; i++)
            {
                AristaVial a = aristas[i];
                // Evitar dibujar dos veces la etiqueta en bidireccionales
                if (string.CompareOrdinal(a.OrigenId, a.DestinoId) > 0 && a.Bidireccional)
                    continue;

                NodoDistribucion? u = _ruteo.Grafo.ObtenerNodo(a.OrigenId);
                NodoDistribucion? v = _ruteo.Grafo.ObtenerNodo(a.DestinoId);
                if (u is null || v is null) continue;

                PointF p1 = MapearPunto(u, margenX, margenY, anchoUtil, altoUtil);
                PointF p2 = MapearPunto(v, margenX, margenY, anchoUtil, altoUtil);
                g.DrawLine(penBase, p1, p2);

                PointF medio = new((p1.X + p2.X) / 2F, (p1.Y + p2.Y) / 2F);
                string etiqueta = $"{a.DistanciaKm:F0} km";
                SizeF sz = g.MeasureString(etiqueta, fontPeso);
                g.FillRectangle(brushFondoPeso, medio.X - sz.Width / 2F - 2, medio.Y - sz.Height / 2F - 1, sz.Width + 4, sz.Height + 2);
                g.DrawString(etiqueta, fontPeso, brushPeso, medio.X - sz.Width / 2F, medio.Y - sz.Height / 2F);
            }

            // 2. Resaltar aristas de la ruta óptima
            if (_rutaResaltada is { ExisteRuta: true, SecuenciaAristas.Length: > 0 })
            {
                using var penHalo = new Pen(Color.FromArgb(90, 6, 182, 212), 9F) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                using var penOptima = new Pen(TemaVisual.CianPrimario, 4F)
                {
                    CustomEndCap = new AdjustableArrowCap(5, 6, true)
                };

                for (int i = 0; i < _rutaResaltada.SecuenciaAristas.Length; i++)
                {
                    AristaVial ar = _rutaResaltada.SecuenciaAristas[i];
                    NodoDistribucion? u = _ruteo.Grafo.ObtenerNodo(ar.OrigenId);
                    NodoDistribucion? v = _ruteo.Grafo.ObtenerNodo(ar.DestinoId);
                    if (u is null || v is null) continue;

                    PointF p1 = MapearPunto(u, margenX, margenY, anchoUtil, altoUtil);
                    PointF p2 = MapearPunto(v, margenX, margenY, anchoUtil, altoUtil);
                    g.DrawLine(penHalo, p1, p2);
                    g.DrawLine(penOptima, p1, p2);
                }
            }

            // 3. Dibujar nodos diferenciados por tipo
            using var fontNodo = new Font("Segoe UI", 8F, FontStyle.Bold);
            for (int i = 0; i < nodos.Length; i++)
            {
                NodoDistribucion nodo = nodos[i];
                PointF centro = MapearPunto(nodo, margenX, margenY, anchoUtil, altoUtil);
                bool enRuta = EstaEnRuta(nodo.Id);
                bool aislado = _ruteo.Grafo.ObtenerAdyacentes(nodo.Id).Length == 0;

                if (enRuta)
                {
                    using var haloBrush = new SolidBrush(Color.FromArgb(110, 245, 158, 11));
                    g.FillEllipse(haloBrush, centro.X - 20, centro.Y - 20, 40, 40);
                }

                Color relleno = aislado
                    ? TemaVisual.Carmesi
                    : nodo.Tipo switch
                    {
                        TipoNodo.AlmacenCentral => TemaVisual.NavyOscuro,
                        TipoNodo.CentroAcopio => TemaVisual.CianPrimario,
                        _ => TemaVisual.AmbarPrioridad
                    };

                using var brush = new SolidBrush(relleno);
                using var penBorde = new Pen(Color.White, 2F);

                if (nodo.Tipo == TipoNodo.AlmacenCentral)
                {
                    g.FillRectangle(brush, centro.X - 13, centro.Y - 13, 26, 26);
                    g.DrawRectangle(penBorde, centro.X - 13, centro.Y - 13, 26, 26);
                }
                else if (nodo.Tipo == TipoNodo.CentroAcopio)
                {
                    PointF[] rombo =
                    [
                        new(centro.X, centro.Y - 15),
                        new(centro.X + 15, centro.Y),
                        new(centro.X, centro.Y + 15),
                        new(centro.X - 15, centro.Y)
                    ];
                    g.FillPolygon(brush, rombo);
                    g.DrawPolygon(penBorde, rombo);
                }
                else
                {
                    g.FillEllipse(brush, centro.X - 12, centro.Y - 12, 24, 24);
                    g.DrawEllipse(penBorde, centro.X - 12, centro.Y - 12, 24, 24);
                }

                SizeF szId = g.MeasureString(nodo.Id, fontNodo);
                g.DrawString(nodo.Id, fontNodo, Brushes.Black, centro.X - szId.Width / 2F, centro.Y + 16);
            }

            // 4. Leyenda inferior
            DibujarLeyenda(g);
        }

        private bool EstaEnRuta(string nodoId)
        {
            if (_rutaResaltada is not { ExisteRuta: true }) return false;
            for (int i = 0; i < _rutaResaltada.SecuenciaNodos.Length; i++)
            {
                if (_rutaResaltada.SecuenciaNodos[i].Id == nodoId)
                    return true;
            }
            return false;
        }

        private static PointF MapearPunto(NodoDistribucion n, int mx, int my, int w, int h) =>
            new(mx + (n.PosX * w), my + (n.PosY * h));

        private void DibujarLeyenda(Graphics g)
        {
            using var font = new Font("Segoe UI", 8F, FontStyle.Regular);
            int y = Height - 20;
            g.FillRectangle(new SolidBrush(TemaVisual.NavyOscuro), 12, y, 12, 12);
            g.DrawString("Almacén Central", font, Brushes.Black, 28, y - 1);

            g.FillEllipse(new SolidBrush(TemaVisual.CianPrimario), 140, y, 12, 12);
            g.DrawString("Centro Acopio (Rombo)", font, Brushes.Black, 156, y - 1);

            g.FillEllipse(new SolidBrush(TemaVisual.AmbarPrioridad), 298, y, 12, 12);
            g.DrawString("Domicilio", font, Brushes.Black, 314, y - 1);

            g.FillEllipse(new SolidBrush(TemaVisual.Carmesi), 382, y, 12, 12);
            g.DrawString("Nodo Aislado / No Conexo", font, Brushes.Black, 398, y - 1);
        }
    }
}
