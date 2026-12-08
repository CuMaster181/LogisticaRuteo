using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Services.Servicios;
using LogisticaRuteo.UI.Tema;

namespace LogisticaRuteo.UI.Controles;

/// <summary>
/// Módulo 1: Gestión de Clientes, Paquetes, Pedidos y visualización en vivo del Buffer de Recepción
/// junto con sus métricas de memoria dinámica y capacidad.
/// </summary>
public sealed class ModuloRecepcionControl : UserControl
{
    private readonly ServicioAlmacenDespacho _almacen;
    private readonly ServicioCatalogoIndexacion _catalogo;
    private readonly ServicioRuteoLogistico _ruteo;
    private readonly Action _notificarCambioGlobal;

    private TextBox _txtClienteId = null!;
    private TextBox _txtClienteNombre = null!;
    private TextBox _txtClienteTel = null!;
    private TextBox _txtClienteDir = null!;

    private TextBox _txtGuia = null!;
    private NumericUpDown _numPeso = null!;
    private NumericUpDown _numVolumen = null!;
    private NumericUpDown _numCp = null!;
    private ComboBox _cmbServicio = null!;
    private NumericUpDown _numUrgencia = null!;
    private TextBox _txtDescripcion = null!;
    private ComboBox _cmbClientes = null!;
    private ComboBox _cmbOrigen = null!;
    private ComboBox _cmbDestino = null!;

    private DataGridView _gridBuffer = null!;
    private Label _lblBufferCantidad = null!;
    private Label _lblBufferCapacidad = null!;
    private Label _lblBufferMemoria = null!;
    private Label _lblBufferResize = null!;
    private ProgressBar _pbBufferUso = null!;

    private int _contadorPedido = 2001;

    /// <summary>
    /// Inicializa el módulo de recepción conectado a los servicios de negocio.
    /// </summary>
    public ModuloRecepcionControl(
        ServicioAlmacenDespacho almacen,
        ServicioCatalogoIndexacion catalogo,
        ServicioRuteoLogistico ruteo,
        Action notificarCambioGlobal)
    {
        _almacen = almacen;
        _catalogo = catalogo;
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
        layoutPrincipal.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 390));
        layoutPrincipal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // Columna Izquierda: Formularios de Cliente y Pedido
        var panelIzq = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 0, 10, 0) };
        var stackIzq = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2
        };

        Panel cardPedido = ConstruirTarjetaPedido();
        cardPedido.Dock = DockStyle.Top;
        cardPedido.Margin = new Padding(0, 0, 0, 10);

        Panel cardCliente = ConstruirTarjetaCliente();
        cardCliente.Dock = DockStyle.Top;

        stackIzq.Controls.Add(cardPedido, 0, 0);
        stackIzq.Controls.Add(cardCliente, 0, 1);
        panelIzq.Controls.Add(stackIzq);

        // Columna Derecha: Métricas de Buffer + DataGridView
        var layoutDer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        layoutDer.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        layoutDer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layoutDer.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        Panel cardMetricas = ConstruirTarjetaMetricasBuffer();
        cardMetricas.Dock = DockStyle.Fill;
        cardMetricas.Margin = new Padding(0, 0, 0, 10);

        Panel cardTabla = TemaVisual.CrearTarjeta("Buffer de Recepción Dinámico (Orden FIFO de Llegada)");
        cardTabla.Dock = DockStyle.Fill;
        cardTabla.Margin = new Padding(0, 0, 0, 10);

        _gridBuffer = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridBuffer);
        _gridBuffer.Columns.Add("IdPedido", "ID Pedido");
        _gridBuffer.Columns.Add("Guia", "Número Guía");
        _gridBuffer.Columns.Add("Cliente", "Cliente");
        _gridBuffer.Columns.Add("Servicio", "Servicio");
        _gridBuffer.Columns.Add("Urgencia", "Urg.");
        _gridBuffer.Columns.Add("Peso", "Peso (kg)");
        _gridBuffer.Columns.Add("CP", "C.P.");
        _gridBuffer.Columns.Add("Destino", "Destino");
        _gridBuffer.Columns["Urgencia"]!.Width = 55;
        _gridBuffer.Columns["CP"]!.Width = 70;
        cardTabla.Controls.Add(_gridBuffer);
        _gridBuffer.BringToFront();

        // Barra de acciones del buffer
        var panelAcciones = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 6, 0, 0)
        };
        Button btnEncolarUno = TemaVisual.CrearBoton("Enviar Siguiente a Cola de Prioridad", TemaVisual.CianPrimario);
        btnEncolarUno.Width = 265;
        btnEncolarUno.Click += (_, _) => EncolarSiguiente();

        Button btnEncolarTodos = TemaVisual.CrearBoton("Clasificar Todo el Buffer en Cola", TemaVisual.PizarraMedio);
        btnEncolarTodos.Width = 240;
        btnEncolarTodos.Margin = new Padding(10, 0, 0, 0);
        btnEncolarTodos.Click += (_, _) => EncolarTodos();

        panelAcciones.Controls.Add(btnEncolarUno);
        panelAcciones.Controls.Add(btnEncolarTodos);

        layoutDer.Controls.Add(cardMetricas, 0, 0);
        layoutDer.Controls.Add(cardTabla, 0, 1);
        layoutDer.Controls.Add(panelAcciones, 0, 2);

        layoutPrincipal.Controls.Add(panelIzq, 0, 0);
        layoutPrincipal.Controls.Add(layoutDer, 1, 0);
        Controls.Add(layoutPrincipal);
    }

    private Panel ConstruirTarjetaPedido()
    {
        Panel card = TemaVisual.CrearTarjeta("Registrar Nuevo Paquete y Pedido");
        card.Height = 415;

        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(0, 4, 0, 0)
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtGuia = new TextBox { Dock = DockStyle.Fill, Text = $"GUIA-2026-{Random.Shared.Next(1000, 9999)}" };
        _cmbClientes = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _numPeso = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Minimum = 0.1M, Maximum = 1000, Value = 12.50M };
        _numVolumen = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 3, Minimum = 0.005M, Maximum = 25, Increment = 0.05M, Value = 0.250M };
        _numCp = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1000, Maximum = 99999, Value = 76230 };
        _cmbServicio = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbServicio.Items.AddRange([TipoServicio.Express, TipoServicio.Estandar]);
        _cmbServicio.SelectedIndex = 0;

        _numUrgencia = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1, Maximum = 5, Value = 4 };
        _cmbOrigen = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbDestino = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _txtDescripcion = new TextBox { Dock = DockStyle.Fill, Text = "Mercancía comercial prioritaria" };

        AgregarFilaForm(tbl, "No. Guía:", _txtGuia, 0);
        AgregarFilaForm(tbl, "Cliente:", _cmbClientes, 1);
        AgregarFilaForm(tbl, "Peso (kg):", _numPeso, 2);
        AgregarFilaForm(tbl, "Volumen (m³):", _numVolumen, 3);
        AgregarFilaForm(tbl, "Código Postal:", _numCp, 4);
        AgregarFilaForm(tbl, "Servicio:", _cmbServicio, 5);
        AgregarFilaForm(tbl, "Urgencia (1-5):", _numUrgencia, 6);
        AgregarFilaForm(tbl, "Nodo Origen:", _cmbOrigen, 7);
        AgregarFilaForm(tbl, "Nodo Destino:", _cmbDestino, 8);
        AgregarFilaForm(tbl, "Descripción:", _txtDescripcion, 9);

        Button btnRegistrar = TemaVisual.CrearBoton("Ingresar Pedido al Buffer", TemaVisual.Esmeralda);
        btnRegistrar.Dock = DockStyle.Bottom;
        btnRegistrar.Click += (_, _) => RegistrarPedido();

        card.Controls.Add(tbl);
        card.Controls.Add(btnRegistrar);
        tbl.BringToFront();
        return card;
    }

    private Panel ConstruirTarjetaCliente()
    {
        Panel card = TemaVisual.CrearTarjeta("Alta Rápida de Cliente");
        card.Height = 205;

        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(0, 4, 0, 0)
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtClienteId = new TextBox { Dock = DockStyle.Fill, Text = "CLI-006" };
        _txtClienteNombre = new TextBox { Dock = DockStyle.Fill };
        _txtClienteTel = new TextBox { Dock = DockStyle.Fill };
        _txtClienteDir = new TextBox { Dock = DockStyle.Fill };

        AgregarFilaForm(tbl, "ID Cliente:", _txtClienteId, 0);
        AgregarFilaForm(tbl, "Nombre:", _txtClienteNombre, 1);
        AgregarFilaForm(tbl, "Teléfono:", _txtClienteTel, 2);
        AgregarFilaForm(tbl, "Dirección:", _txtClienteDir, 3);

        Button btnCliente = TemaVisual.CrearBoton("Guardar Cliente", TemaVisual.CianPrimario);
        btnCliente.Dock = DockStyle.Bottom;
        btnCliente.Click += (_, _) => RegistrarCliente();

        card.Controls.Add(tbl);
        card.Controls.Add(btnCliente);
        tbl.BringToFront();
        return card;
    }

    private Panel ConstruirTarjetaMetricasBuffer()
    {
        Panel card = TemaVisual.CrearTarjeta("Estado de Memoria Dinámica - BufferRecepcionPropio<Pedido>");

        var gridMetricas = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 2
        };
        for (int i = 0; i < 4; i++)
            gridMetricas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        gridMetricas.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        gridMetricas.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

        _lblBufferCantidad = CrearEtiquetaMetrica("Elementos: 0");
        _lblBufferCapacidad = CrearEtiquetaMetrica("Capacidad: 16");
        _lblBufferMemoria = CrearEtiquetaMetrica("Memoria: 0 B");
        _lblBufferResize = CrearEtiquetaMetrica("Redimensiones: 0");

        _pbBufferUso = new ProgressBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100, Style = ProgressBarStyle.Continuous };

        gridMetricas.Controls.Add(_lblBufferCantidad, 0, 0);
        gridMetricas.Controls.Add(_lblBufferCapacidad, 1, 0);
        gridMetricas.Controls.Add(_lblBufferMemoria, 2, 0);
        gridMetricas.Controls.Add(_lblBufferResize, 3, 0);
        gridMetricas.Controls.Add(_pbBufferUso, 0, 1);
        gridMetricas.SetColumnSpan(_pbBufferUso, 4);

        card.Controls.Add(gridMetricas);
        gridMetricas.BringToFront();
        return card;
    }

    private void RegistrarCliente()
    {
        try
        {
            var cliente = new Cliente(
                _txtClienteId.Text,
                _txtClienteNombre.Text,
                _txtClienteTel.Text,
                "contacto@cliente.mx",
                _txtClienteDir.Text);

            _almacen.RegistrarCliente(cliente);
            _txtClienteId.Text = $"CLI-{_almacen.ObtenerClientes().Length + 1:D3}";
            _txtClienteNombre.Clear();
            _txtClienteTel.Clear();
            _txtClienteDir.Clear();
            RefrescarDatos();
            MessageBox.Show($"Cliente '{cliente.Nombre}' registrado correctamente.", "Recepción", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Validación de Cliente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RegistrarPedido()
    {
        try
        {
            if (_cmbClientes.SelectedItem is not Cliente cliente)
                throw new InvalidOperationException("Seleccione un cliente válido.");

            string origenId = (_cmbOrigen.SelectedItem as NodoDistribucion)?.Id ?? "ALM-CDMX";
            string destinoId = (_cmbDestino.SelectedItem as NodoDistribucion)?.Id ?? "DOM-01";
            var servicio = (TipoServicio)(_cmbServicio.SelectedItem ?? TipoServicio.Estandar);

            var paquete = new Paquete(
                _txtGuia.Text,
                (double)_numPeso.Value,
                (double)_numVolumen.Value,
                (int)_numCp.Value,
                servicio,
                (int)_numUrgencia.Value,
                _txtDescripcion.Text,
                destinoId);

            _catalogo.IndexarPaquete(paquete, lanzarSiDuplicado: true);

            var pedido = new Pedido(
                $"PED-{_contadorPedido++}",
                cliente.Id,
                cliente.Nombre,
                paquete,
                origenId,
                destinoId);

            _almacen.RegistrarPedidoEnRecepcion(pedido);
            _txtGuia.Text = $"GUIA-2026-{Random.Shared.Next(1000, 9999)}";
            _notificarCambioGlobal();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error al Registrar Pedido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EncolarSiguiente()
    {
        try
        {
            Pedido movido = _almacen.EncolarSiguienteDesdeBuffer();
            _notificarCambioGlobal();
            MessageBox.Show($"Pedido {movido.Id} ({movido.Paquete.Servicio}) movido a la Cola de Prioridad.", "Clasificación", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Buffer Vacío", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EncolarTodos()
    {
        int total = _almacen.EncolarTodosDesdeBuffer();
        _notificarCambioGlobal();
        MessageBox.Show($"Se transfirieron {total} pedidos del buffer a la Cola de Prioridad.", "Clasificación Masiva", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>
    /// Actualiza los selectores, tabla del buffer y métricas de memoria.
    /// </summary>
    public void RefrescarDatos()
    {
        // Selectores de clientes y nodos
        object? selCli = _cmbClientes.SelectedItem;
        _cmbClientes.Items.Clear();
        foreach (Cliente c in _almacen.ObtenerClientes())
            _cmbClientes.Items.Add(c);
        if (_cmbClientes.Items.Count > 0)
            _cmbClientes.SelectedIndex = selCli is Cliente sc ? Math.Max(0, _cmbClientes.Items.IndexOf(sc)) : 0;

        NodoDistribucion[] nodos = _ruteo.Grafo.ObtenerNodos();
        _cmbOrigen.Items.Clear();
        _cmbDestino.Items.Clear();
        foreach (NodoDistribucion n in nodos)
        {
            if (n.Tipo != TipoNodo.DomicilioEntrega)
                _cmbOrigen.Items.Add(n);
            _cmbDestino.Items.Add(n);
        }
        if (_cmbOrigen.Items.Count > 0 && _cmbOrigen.SelectedIndex < 0) _cmbOrigen.SelectedIndex = 0;
        if (_cmbDestino.Items.Count > 0 && _cmbDestino.SelectedIndex < 0) _cmbDestino.SelectedIndex = Math.Max(0, _cmbDestino.Items.Count - 2);

        // Buffer grid
        _gridBuffer.Rows.Clear();
        Pedido[] buffer = _almacen.ObtenerBufferRecepcion();
        foreach (Pedido p in buffer)
        {
            int r = _gridBuffer.Rows.Add(
                p.Id,
                p.Paquete.NumeroGuia,
                p.NombreCliente,
                p.Paquete.Servicio.ToString(),
                p.Paquete.NivelUrgencia,
                p.Paquete.PesoKg.ToString("F2"),
                p.Paquete.CodigoPostal.ToString("D5"),
                p.NodoDestinoId);

            if (p.Paquete.Servicio == TipoServicio.Express)
                _gridBuffer.Rows[r].DefaultCellStyle.BackColor = TemaVisual.AmbarSuave;
        }

        // Métricas
        EstadisticasBuffer stats = _almacen.ObtenerEstadisticasBuffer();
        _lblBufferCantidad.Text = $"En Buffer: {stats.Cantidad} / Max {stats.CapacidadMaxima:N0}";
        _lblBufferCapacidad.Text = $"Capacidad Arreglo: {stats.CapacidadActual} ({stats.FactorUsoPorcentaje:F1}%)";
        _lblBufferMemoria.Text = $"Memoria Est.: {stats.MemoriaEstimadaBytes:N0} B";
        _lblBufferResize.Text = $"Redimensiones: {stats.TotalRedimensionamientos}";
        _pbBufferUso.Value = (int)Math.Clamp(stats.FactorUsoPorcentaje, 0, 100);
    }

    private static void AgregarFilaForm(TableLayoutPanel tbl, string etiqueta, Control control, int fila)
    {
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        var lbl = new Label
        {
            Text = etiqueta,
            Font = TemaVisual.FuenteNormal,
            ForeColor = TemaVisual.TextoPrincipal,
            TextAlign = ContentAlignment.MiddleLeft,
            Dock = DockStyle.Fill
        };
        control.Margin = new Padding(0, 3, 0, 3);
        tbl.Controls.Add(lbl, 0, fila);
        tbl.Controls.Add(control, 1, fila);
    }

    private static Label CrearEtiquetaMetrica(string texto) => new()
    {
        Text = texto,
        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
        ForeColor = TemaVisual.CianPrimario,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft
    };
}
