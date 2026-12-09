using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Forms.Tema;
using LogisticaRuteo.Services.Servicios;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Módulo 1: alta de clientes y paquetes, asignación obligatoria del almacén físico de origen,
/// buffer de recepción FIFO y métricas de memoria dinámica.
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
    private ComboBox _cmbAlmacenOrigen = null!;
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
        ConstruirInterfaz();
        TemaVisual.ConfigurarModulo(this, new Size(1120, 700));
        RefrescarDatos();
    }

    private void ConstruirInterfaz()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(14) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 400));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Columna izquierda: formularios con altura fija por fila (con desplazamiento si hace falta)
        var izquierda = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, 12, 0) };
        izquierda.RowStyles.Add(new RowStyle(SizeType.Absolute, 474));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Absolute, 266));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Panel cardPedido = TemaVisual.CrearTarjeta("Registrar nuevo paquete y pedido", out Panel cuerpoPedido);
        cardPedido.Dock = DockStyle.Fill;
        cardPedido.Margin = new Padding(0, 0, 0, 10);
        cuerpoPedido.Controls.Add(ConstruirFormularioPedido());

        Panel cardCliente = TemaVisual.CrearTarjeta("Alta rápida de cliente", out Panel cuerpoCliente);
        cardCliente.Dock = DockStyle.Fill;
        cardCliente.Margin = new Padding(0, 0, 0, 10);
        cuerpoCliente.Controls.Add(ConstruirFormularioCliente());

        izquierda.Controls.Add(cardPedido, 0, 0);
        izquierda.Controls.Add(cardCliente, 0, 1);

        // Columna derecha: métricas, buffer y acciones
        var derecha = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        derecha.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
        derecha.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        derecha.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));

        Panel cardMetricas = ConstruirTarjetaMetricasBuffer();
        cardMetricas.Dock = DockStyle.Fill;
        cardMetricas.Margin = new Padding(0, 0, 0, 10);

        Panel cardTabla = TemaVisual.CrearTarjeta("Buffer de recepción dinámico (orden FIFO de llegada)", out Panel cuerpoTabla);
        cardTabla.Dock = DockStyle.Fill;
        cardTabla.Margin = new Padding(0, 0, 0, 10);

        _gridBuffer = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridBuffer);
        _gridBuffer.Columns.Add("IdPedido", "ID Pedido");
        _gridBuffer.Columns.Add("Guia", "Número guía");
        _gridBuffer.Columns.Add("Cliente", "Cliente");
        _gridBuffer.Columns.Add("Servicio", "Servicio");
        _gridBuffer.Columns.Add("Urgencia", "Urg.");
        _gridBuffer.Columns.Add("Peso", "Peso (kg)");
        _gridBuffer.Columns.Add("CP", "C.P.");
        _gridBuffer.Columns.Add("Almacen", "Almacén origen");
        _gridBuffer.Columns.Add("Destino", "Destino");
        _gridBuffer.Columns["Urgencia"]!.FillWeight = 60;
        _gridBuffer.Columns["CP"]!.FillWeight = 70;
        cuerpoTabla.Controls.Add(_gridBuffer);

        var panelAcciones = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 8, 0, 0) };
        Button btnEncolarUno = TemaVisual.CrearBoton("Enviar siguiente a cola de prioridad", TemaVisual.CianPrimario);
        btnEncolarUno.Click += (_, _) => EncolarSiguiente();
        Button btnEncolarTodos = TemaVisual.CrearBoton("Clasificar todo el buffer en cola", TemaVisual.PizarraMedio);
        btnEncolarTodos.Click += (_, _) => EncolarTodos();
        panelAcciones.Controls.Add(btnEncolarUno);
        panelAcciones.Controls.Add(btnEncolarTodos);

        derecha.Controls.Add(cardMetricas, 0, 0);
        derecha.Controls.Add(cardTabla, 0, 1);
        derecha.Controls.Add(panelAcciones, 0, 2);

        layout.Controls.Add(izquierda, 0, 0);
        layout.Controls.Add(derecha, 1, 0);
        Controls.Add(layout);
    }

    private TableLayoutPanel ConstruirFormularioPedido()
    {
        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(4, 2, 4, 2) };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtGuia = new TextBox { Text = $"GUIA-2026-{Random.Shared.Next(1000, 9999)}" };
        _cmbClientes = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _numPeso = new NumericUpDown { DecimalPlaces = 2, Minimum = 0.1M, Maximum = 1000, Value = 12.50M };
        _numVolumen = new NumericUpDown { DecimalPlaces = 3, Minimum = 0.005M, Maximum = 25, Increment = 0.05M, Value = 0.250M };
        _numCp = new NumericUpDown { Minimum = 1000, Maximum = 99999, Value = 76230 };
        _cmbServicio = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbServicio.Items.Add(TipoServicio.Express);
        _cmbServicio.Items.Add(TipoServicio.Estandar);
        _cmbServicio.SelectedIndex = 0;
        _numUrgencia = new NumericUpDown { Minimum = 1, Maximum = 5, Value = 4 };
        _cmbAlmacenOrigen = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbDestino = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _txtDescripcion = new TextBox { Text = "Mercancía comercial prioritaria" };

        AgregarFilaForm(tbl, "No. guía:", _txtGuia);
        AgregarFilaForm(tbl, "Cliente:", _cmbClientes);
        AgregarFilaForm(tbl, "Peso (kg):", _numPeso);
        AgregarFilaForm(tbl, "Volumen (m³):", _numVolumen);
        AgregarFilaForm(tbl, "Código postal:", _numCp);
        AgregarFilaForm(tbl, "Servicio:", _cmbServicio);
        AgregarFilaForm(tbl, "Urgencia (1-5):", _numUrgencia);
        AgregarFilaForm(tbl, "Almacén de origen:", _cmbAlmacenOrigen);
        AgregarFilaForm(tbl, "Nodo destino:", _cmbDestino);
        AgregarFilaForm(tbl, "Descripción:", _txtDescripcion);

        Button btnRegistrar = TemaVisual.CrearBoton("Ingresar pedido al buffer", TemaVisual.Esmeralda);
        btnRegistrar.Dock = DockStyle.Fill;
        btnRegistrar.AutoSize = false;
        btnRegistrar.Margin = new Padding(0, 6, 0, 0);
        btnRegistrar.Click += (_, _) => RegistrarPedido();
        AgregarFilaCompleta(tbl, btnRegistrar);
        return tbl;
    }

    private TableLayoutPanel ConstruirFormularioCliente()
    {
        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(4, 2, 4, 2) };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtClienteId = new TextBox { Text = "CLI-006" };
        _txtClienteNombre = new TextBox();
        _txtClienteTel = new TextBox();
        _txtClienteDir = new TextBox();

        AgregarFilaForm(tbl, "ID cliente:", _txtClienteId);
        AgregarFilaForm(tbl, "Nombre:", _txtClienteNombre);
        AgregarFilaForm(tbl, "Teléfono:", _txtClienteTel);
        AgregarFilaForm(tbl, "Dirección:", _txtClienteDir);

        Button btnCliente = TemaVisual.CrearBoton("Guardar cliente", TemaVisual.CianPrimario);
        btnCliente.Dock = DockStyle.Fill;
        btnCliente.AutoSize = false;
        btnCliente.Margin = new Padding(0, 6, 0, 0);
        btnCliente.Click += (_, _) => RegistrarCliente();
        AgregarFilaCompleta(tbl, btnCliente);
        return tbl;
    }

    private Panel ConstruirTarjetaMetricasBuffer()
    {
        Panel card = TemaVisual.CrearTarjeta("Estado de memoria dinámica · BufferRecepcionPropio<Pedido>", out Panel cuerpo);

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
        for (int i = 0; i < 4; i++)
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));

        _lblBufferCantidad = CrearEtiquetaMetrica("En buffer: 0");
        _lblBufferCapacidad = CrearEtiquetaMetrica("Capacidad: 16");
        _lblBufferMemoria = CrearEtiquetaMetrica("Memoria: 0 B");
        _lblBufferResize = CrearEtiquetaMetrica("Redimensiones: 0");
        _pbBufferUso = new ProgressBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100 };

        grid.Controls.Add(_lblBufferCantidad, 0, 0);
        grid.Controls.Add(_lblBufferCapacidad, 1, 0);
        grid.Controls.Add(_lblBufferMemoria, 2, 0);
        grid.Controls.Add(_lblBufferResize, 3, 0);
        grid.Controls.Add(_pbBufferUso, 0, 1);
        grid.SetColumnSpan(_pbBufferUso, 4);

        cuerpo.Controls.Add(grid);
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
            MessageBox.Show(this, $"Cliente '{cliente.Nombre}' registrado correctamente.", "Recepción", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Validación de cliente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RegistrarPedido()
    {
        try
        {
            if (_cmbClientes.SelectedItem is not Cliente cliente)
                throw new InvalidOperationException("Seleccione un cliente válido.");
            if (_cmbAlmacenOrigen.SelectedItem is not NodoDistribucion almacenOrigen)
                throw new InvalidOperationException("Seleccione el almacén físico donde se recibe el paquete.");
            if (_cmbDestino.SelectedItem is not NodoDistribucion destino)
                throw new InvalidOperationException("Seleccione el nodo destino del envío.");

            var servicio = (TipoServicio)(_cmbServicio.SelectedItem ?? TipoServicio.Estandar);

            var paquete = new Paquete(
                _txtGuia.Text,
                (double)_numPeso.Value,
                (double)_numVolumen.Value,
                (int)_numCp.Value,
                servicio,
                (int)_numUrgencia.Value,
                _txtDescripcion.Text,
                almacenOrigen.Id,
                destino.Id);

            _catalogo.IndexarPaquete(paquete, lanzarSiDuplicado: true);

            var pedido = new Pedido(
                $"PED-{_contadorPedido++}",
                cliente.Id,
                cliente.Nombre,
                paquete,
                almacenOrigen.Id,
                destino.Id);

            _almacen.RegistrarPedidoEnRecepcion(pedido);
            _txtGuia.Text = $"GUIA-2026-{Random.Shared.Next(1000, 9999)}";
            _notificarCambioGlobal();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Error al registrar pedido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EncolarSiguiente()
    {
        try
        {
            Pedido movido = _almacen.EncolarSiguienteDesdeBuffer();
            _notificarCambioGlobal();
            MessageBox.Show(this, $"Pedido {movido.Id} ({movido.Paquete.Servicio}) movido a la cola de prioridad.", "Clasificación", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Buffer vacío", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EncolarTodos()
    {
        int total = _almacen.EncolarTodosDesdeBuffer();
        _notificarCambioGlobal();
        MessageBox.Show(this, $"Se transfirieron {total} pedidos del buffer a la cola de prioridad.", "Clasificación masiva", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>
    /// Actualiza clientes, selectores de nodos, tabla del buffer y métricas de memoria.
    /// </summary>
    public void RefrescarDatos()
    {
        object? selCliente = _cmbClientes.SelectedItem;
        _cmbClientes.Items.Clear();
        foreach (Cliente c in _almacen.ObtenerClientes())
            _cmbClientes.Items.Add(c);
        if (_cmbClientes.Items.Count > 0)
            _cmbClientes.SelectedIndex = selCliente is Cliente sc ? Math.Max(0, _cmbClientes.Items.IndexOf(sc)) : 0;

        NodoDistribucion[] nodos = _ruteo.Grafo.ObtenerNodos();
        string? idAlmacen = (_cmbAlmacenOrigen.SelectedItem as NodoDistribucion)?.Id;
        string? idDestino = (_cmbDestino.SelectedItem as NodoDistribucion)?.Id;

        _cmbAlmacenOrigen.Items.Clear();
        _cmbDestino.Items.Clear();
        foreach (NodoDistribucion n in nodos)
        {
            if (n.Tipo == TipoNodo.Almacen)
                _cmbAlmacenOrigen.Items.Add(n);
            else
                _cmbDestino.Items.Add(n);
        }
        if (_cmbAlmacenOrigen.Items.Count > 0)
            _cmbAlmacenOrigen.SelectedIndex = Math.Max(0, IndiceDe(_cmbAlmacenOrigen, idAlmacen));
        if (_cmbDestino.Items.Count > 0)
            _cmbDestino.SelectedIndex = Math.Max(0, IndiceDe(_cmbDestino, idDestino));

        _gridBuffer.Rows.Clear();
        Pedido[] buffer = _almacen.ObtenerBufferRecepcion();
        foreach (Pedido p in buffer)
        {
            int fila = _gridBuffer.Rows.Add(
                p.Id,
                p.Paquete.NumeroGuia,
                p.NombreCliente,
                p.Paquete.Servicio.ToString(),
                p.Paquete.NivelUrgencia,
                p.Paquete.PesoKg.ToString("F2"),
                p.Paquete.CodigoPostal.ToString("D5"),
                p.NodoOrigenId,
                p.NodoDestinoId);

            if (p.Paquete.Servicio == TipoServicio.Express)
                _gridBuffer.Rows[fila].DefaultCellStyle.BackColor = TemaVisual.AmbarSuave;
        }

        EstadisticasBuffer stats = _almacen.ObtenerEstadisticasBuffer();
        _lblBufferCantidad.Text = $"En buffer: {stats.Cantidad} / máx. {stats.CapacidadMaxima:N0}";
        _lblBufferCapacidad.Text = $"Capacidad arreglo: {stats.CapacidadActual} ({stats.FactorUsoPorcentaje:F1}%)";
        _lblBufferMemoria.Text = $"Memoria est.: {stats.MemoriaEstimadaBytes:N0} B";
        _lblBufferResize.Text = $"Redimensiones: {stats.TotalRedimensionamientos}";
        _pbBufferUso.Value = (int)Math.Clamp(stats.FactorUsoPorcentaje, 0, 100);
    }

    private static int IndiceDe(ComboBox cmb, string? id)
    {
        if (!string.IsNullOrEmpty(id))
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (cmb.Items[i] is NodoDistribucion n && n.Id == id)
                    return i;
            }
        }
        return 0;
    }

    private static void AgregarFilaForm(TableLayoutPanel tbl, string etiqueta, Control control)
    {
        int fila = tbl.RowStyles.Count;
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        tbl.RowCount = fila + 1;

        var lbl = new Label
        {
            Text = etiqueta,
            Font = TemaVisual.FuenteNormal,
            ForeColor = TemaVisual.TextoPrincipal,
            TextAlign = ContentAlignment.MiddleLeft,
            Dock = DockStyle.Fill
        };
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(0, 4, 0, 4);
        tbl.Controls.Add(lbl, 0, fila);
        tbl.Controls.Add(control, 1, fila);
    }

    private static void AgregarFilaCompleta(TableLayoutPanel tbl, Control control)
    {
        int fila = tbl.RowStyles.Count;
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        tbl.RowCount = fila + 1;
        tbl.Controls.Add(control, 0, fila);
        tbl.SetColumnSpan(control, 2);
    }

    private static Label CrearEtiquetaMetrica(string texto) => new()
    {
        Text = texto,
        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
        ForeColor = TemaVisual.CianPrimario,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true
    };
}
