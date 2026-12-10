using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Forms.Tema;
using LogisticaRuteo.Services.Servicios;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Módulo 2: cola de prioridad en vivo, despacho consolidado en ruta por almacén, flota independiente
/// por almacén, entregas por parada y pila de auditoría con rollback.
/// </summary>
public sealed class ModuloDespachoControl : UserControl
{
    private readonly ServicioAlmacenDespacho _almacen;
    private readonly ServicioDespachoRuta _despachoRuta;
    private readonly ServicioRuteoLogistico _ruteo;
    private readonly Action _notificarCambioGlobal;

    private DataGridView _gridCola = null!;
    private Label _lblAyudaCola = null!;
    private Label _lblPedidoRuta = null!;
    private ComboBox _cmbAlmacenSalida = null!;
    private ComboBox _cmbVehiculoRuta = null!;
    private TextBox _txtHojaRuta = null!;
    private DataGridView _gridCargaRuta = null!;
    private DataGridView _gridEntregasRuta = null!;
    private DataGridView _gridOmitidos = null!;

    private ComboBox _cmbAlmacenFlota = null!;
    private ComboBox _cmbVehiculos = null!;
    private Label _lblInfoPeso = null!;
    private ProgressBar _pbPesoVehiculo = null!;
    private Label _lblInfoVolumen = null!;
    private ProgressBar _pbVolumenVehiculo = null!;
    private DataGridView _gridCargaVehiculo = null!;

    private DataGridView _gridPila = null!;
    private Label _lblPilaEstado = null!;

    /// <summary>
    /// Inicializa el módulo de despacho, ruta consolidada, flota por almacén y auditoría.
    /// </summary>
    public ModuloDespachoControl(
        ServicioAlmacenDespacho almacen,
        ServicioDespachoRuta despachoRuta,
        ServicioRuteoLogistico ruteo,
        Action notificarCambioGlobal)
    {
        _almacen = almacen;
        _despachoRuta = despachoRuta;
        _ruteo = ruteo;
        _notificarCambioGlobal = notificarCambioGlobal;

        BackColor = TemaVisual.FondoContenido;
        Dock = DockStyle.Fill;
        ConstruirInterfaz();
        TemaVisual.ConfigurarModulo(this, new Size(1180, 880));
        RefrescarDatos();
    }

    private void ConstruirInterfaz()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(14) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));

        layout.Controls.Add(ConstruirTarjetaCola(), 0, 0);
        layout.Controls.Add(ConstruirTarjetaRutaConsolidada(), 0, 1);
        layout.Controls.Add(ConstruirTarjetaFlota(), 1, 0);
        layout.Controls.Add(ConstruirTarjetaPila(), 1, 1);
        Controls.Add(layout);
    }

    private Panel ConstruirTarjetaCola()
    {
        Panel card = TemaVisual.CrearTarjeta("Cola de prioridad en vivo (heap: Express sobre Estándar)", out Panel cuerpo);
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 10, 10);

        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        _gridCola = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridCola);
        _gridCola.Columns.Add("Orden", "#");
        _gridCola.Columns.Add("Pedido", "Pedido");
        _gridCola.Columns.Add("Guia", "Guía");
        _gridCola.Columns.Add("Almacen", "Almacén");
        _gridCola.Columns.Add("Servicio", "Servicio");
        _gridCola.Columns.Add("Urgencia", "Urg.");
        _gridCola.Columns.Add("Peso", "Peso (kg)");
        _gridCola.Columns.Add("Puntaje", "Prioridad");
        _gridCola.Columns["Orden"]!.FillWeight = 40;
        _gridCola.Columns["Urgencia"]!.FillWeight = 55;
        _gridCola.SelectionChanged += (_, _) => ActualizarResumenPedidoSeleccionado();

        _lblAyudaCola = TemaVisual.CrearEtiquetaEstado(
            "Seleccione un pedido para despacharlo con ruta; sin selección se usa el de mayor prioridad.",
            TemaVisual.TextoSecundario, TemaVisual.FuentePequena);

        tbl.Controls.Add(_gridCola, 0, 0);
        tbl.Controls.Add(_lblAyudaCola, 0, 1);
        cuerpo.Controls.Add(tbl);
        return card;
    }

    private Panel ConstruirTarjetaRutaConsolidada()
    {
        Panel card = TemaVisual.CrearTarjeta("Despacho consolidado en ruta (Dijkstra desde el almacén real + carga por ruta)", out Panel cuerpo);
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 10, 0);

        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var controles = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 4, 0, 0) };
        _cmbAlmacenSalida = new ComboBox { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbAlmacenSalida.SelectedIndexChanged += (_, _) => RellenarVehiculosRuta();
        _cmbVehiculoRuta = new ComboBox { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        Button btnRuta = TemaVisual.CrearBoton("Despachar con ruta", TemaVisual.CianPrimario);
        btnRuta.Click += (_, _) => DespacharConRuta();

        controles.Controls.Add(new Label { Text = "Almacén:", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
        controles.Controls.Add(_cmbAlmacenSalida);
        controles.Controls.Add(new Label { Text = "Vehículo:", AutoSize = true, Margin = new Padding(10, 8, 4, 0) });
        controles.Controls.Add(_cmbVehiculoRuta);
        controles.Controls.Add(btnRuta);

        _lblPedidoRuta = TemaVisual.CrearEtiquetaEstado("Sin pedido seleccionado.", TemaVisual.CianPrimario, new Font("Segoe UI", 8.5F, FontStyle.Bold));

        var pestanas = new TabControl { Dock = DockStyle.Fill, Font = TemaVisual.FuenteNormal };

        var tabHoja = new TabPage("Hoja de ruta del transportista");
        _txtHojaRuta = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Font = TemaVisual.FuenteMono,
            BackColor = Color.White
        };
        tabHoja.Controls.Add(_txtHojaRuta);

        var tabEntregas = new TabPage("Entregas por parada");
        _gridEntregasRuta = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridEntregasRuta);
        _gridEntregasRuta.Columns.Add("Parada", "Parada");
        _gridEntregasRuta.Columns.Add("Vertice", "Vértice");
        _gridEntregasRuta.Columns.Add("Nivel", "Nivel");
        _gridEntregasRuta.Columns.Add("Guia", "Guía");
        _gridEntregasRuta.Columns.Add("Pedido", "Pedido");
        _gridEntregasRuta.Columns.Add("Servicio", "Servicio");
        _gridEntregasRuta.Columns.Add("Peso", "Peso (kg)");
        _gridEntregasRuta.Columns.Add("Prioridad", "Prioridad");
        _gridEntregasRuta.Columns["Parada"]!.FillWeight = 50;
        tabEntregas.Controls.Add(_gridEntregasRuta);

        var tabCarga = new TabPage("Carga del camión");
        _gridCargaRuta = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridCargaRuta);
        _gridCargaRuta.Columns.Add("Pedido", "Pedido");
        _gridCargaRuta.Columns.Add("Guia", "Guía");
        _gridCargaRuta.Columns.Add("Servicio", "Servicio");
        _gridCargaRuta.Columns.Add("Peso", "Peso (kg)");
        _gridCargaRuta.Columns.Add("Origen", "Almacén origen");
        _gridCargaRuta.Columns.Add("Destino", "Destino");
        tabCarga.Controls.Add(_gridCargaRuta);

        var tabOmitidos = new TabPage("Omitidos (no subieron)");
        _gridOmitidos = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridOmitidos);
        _gridOmitidos.Columns.Add("Motivo", "Motivo");
        _gridOmitidos.Columns.Add("Pedido", "Pedido");
        _gridOmitidos.Columns.Add("Guia", "Guía");
        _gridOmitidos.Columns.Add("Origen", "Está en");
        _gridOmitidos.Columns.Add("Destino", "Destino");
        _gridOmitidos.Columns.Add("Peso", "Peso (kg)");
        tabOmitidos.Controls.Add(_gridOmitidos);

        pestanas.TabPages.Add(tabHoja);
        pestanas.TabPages.Add(tabEntregas);
        pestanas.TabPages.Add(tabCarga);
        pestanas.TabPages.Add(tabOmitidos);

        tbl.Controls.Add(controles, 0, 0);
        tbl.Controls.Add(_lblPedidoRuta, 0, 1);
        tbl.Controls.Add(pestanas, 0, 2);
        cuerpo.Controls.Add(tbl);
        return card;
    }

    private Panel ConstruirTarjetaFlota()
    {
        Panel card = TemaVisual.CrearTarjeta("Flota independiente por almacén y carga de cada camión", out Panel cuerpo);
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 0, 10);

        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7 };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _cmbAlmacenFlota = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 6, 0, 4) };
        _cmbAlmacenFlota.SelectedIndexChanged += (_, _) => RellenarVehiculosFlota();

        _cmbVehiculos = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 6, 8, 4) };
        _cmbVehiculos.SelectedIndexChanged += (_, _) => ActualizarDetalleVehiculo();
        Button btnDirecto = TemaVisual.CrearBoton("Asignar siguiente (sin ruta)", TemaVisual.PizarraMedio);
        btnDirecto.Dock = DockStyle.Fill;
        btnDirecto.AutoSize = false;
        btnDirecto.Margin = new Padding(0, 4, 0, 4);
        btnDirecto.Click += (_, _) => AsignarSiguienteAVehiculo();

        _lblInfoPeso = new Label { Text = "Carga peso: 0 / 0 kg", Font = TemaVisual.FuentePequena, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        _pbPesoVehiculo = new ProgressBar { Dock = DockStyle.Fill };
        _lblInfoVolumen = new Label { Text = "Volumen: 0 / 0 m³", Font = TemaVisual.FuentePequena, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        _pbVolumenVehiculo = new ProgressBar { Dock = DockStyle.Fill };

        _gridCargaVehiculo = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridCargaVehiculo);
        _gridCargaVehiculo.Columns.Add("Pedido", "Pedido");
        _gridCargaVehiculo.Columns.Add("Guia", "Guía");
        _gridCargaVehiculo.Columns.Add("Servicio", "Servicio");
        _gridCargaVehiculo.Columns.Add("Peso", "Peso (kg)");
        _gridCargaVehiculo.Columns.Add("Destino", "Destino");

        tbl.Controls.Add(_cmbAlmacenFlota, 0, 0);
        tbl.SetColumnSpan(_cmbAlmacenFlota, 2);
        tbl.Controls.Add(_cmbVehiculos, 0, 1);
        tbl.Controls.Add(btnDirecto, 1, 1);
        tbl.Controls.Add(_lblInfoPeso, 0, 2);
        tbl.SetColumnSpan(_lblInfoPeso, 2);
        tbl.Controls.Add(_pbPesoVehiculo, 0, 3);
        tbl.SetColumnSpan(_pbPesoVehiculo, 2);
        tbl.Controls.Add(_lblInfoVolumen, 0, 4);
        tbl.SetColumnSpan(_lblInfoVolumen, 2);
        tbl.Controls.Add(_pbVolumenVehiculo, 0, 5);
        tbl.SetColumnSpan(_pbVolumenVehiculo, 2);
        tbl.Controls.Add(_gridCargaVehiculo, 0, 6);
        tbl.SetColumnSpan(_gridCargaVehiculo, 2);

        cuerpo.Controls.Add(tbl);
        return card;
    }

    private Panel ConstruirTarjetaPila()
    {
        Panel card = TemaVisual.CrearTarjeta("Pila de auditoría transaccional (PilaEnlazada LIFO)", out Panel cuerpo);
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 0, 10);

        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        _gridPila = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridPila);
        _gridPila.Columns.Add("Traza", "ID traza");
        _gridPila.Columns.Add("Op", "Operación");
        _gridPila.Columns.Add("Pedido", "Pedido");
        _gridPila.Columns.Add("Transicion", "Cambio estado");
        _gridPila.Columns.Add("Detalle", "Detalle");
        _gridPila.Columns["Traza"]!.FillWeight = 60;

        _lblPilaEstado = TemaVisual.CrearEtiquetaEstado("Tope de pila: 0 operaciones", TemaVisual.PizarraMedio, new Font("Segoe UI", 9F, FontStyle.Bold));

        Button btnRevertir = TemaVisual.CrearBoton("Revertir última operación (undo / rollback)", TemaVisual.Carmesi);
        btnRevertir.Dock = DockStyle.Fill;
        btnRevertir.AutoSize = false;
        btnRevertir.Margin = new Padding(0, 6, 0, 0);
        btnRevertir.Click += (_, _) => RevertirUltimaOperacion();

        tbl.Controls.Add(_gridPila, 0, 0);
        tbl.Controls.Add(_lblPilaEstado, 0, 1);
        tbl.Controls.Add(btnRevertir, 0, 2);
        cuerpo.Controls.Add(tbl);
        return card;
    }

    private string? PedidoSeleccionadoId()
    {
        if (_gridCola.CurrentRow is { } fila && fila.Cells["Pedido"].Value is string seleccionado)
            return seleccionado;
        if (_gridCola.Rows.Count > 0)
            return _gridCola.Rows[0].Cells["Pedido"].Value?.ToString();
        return null;
    }

    private void ActualizarResumenPedidoSeleccionado()
    {
        string? id = PedidoSeleccionadoId();
        if (id is null)
        {
            _lblPedidoRuta.Text = "No hay pedidos en la cola de prioridad.";
            return;
        }

        Pedido? p = _almacen.BuscarPendiente(id);
        if (p is null)
        {
            _lblPedidoRuta.Text = "El pedido seleccionado ya no está pendiente.";
            return;
        }

        _lblPedidoRuta.Text =
            $"Pedido {p.Id} · guía {p.Paquete.NumeroGuia} · reside en {p.NodoOrigenId} · destino {p.NodoDestinoId} · {p.Paquete.PesoKg:F2} kg";

        // Preselecciona el almacén real del paquete para evitar un despacho incorrecto
        SeleccionarPorId(_cmbAlmacenSalida, p.NodoOrigenId);
    }

    private void DespacharConRuta()
    {
        try
        {
            string? pedidoId = PedidoSeleccionadoId();
            if (pedidoId is null)
                throw new InvalidOperationException("No hay pedidos pendientes en la cola de prioridad.");
            if (_cmbAlmacenSalida.SelectedItem is not NodoDistribucion almacenSeleccionado)
                throw new InvalidOperationException("Seleccione el almacén de salida.");

            Pedido pedido = _almacen.BuscarPendiente(pedidoId)
                ?? throw new InvalidOperationException("El pedido seleccionado ya no está pendiente.");

            // El paquete solo puede salir de su almacén real: si no coincide, se redirige y se avisa.
            if (!string.Equals(almacenSeleccionado.Id, pedido.NodoOrigenId, StringComparison.OrdinalIgnoreCase))
            {
                SeleccionarPorId(_cmbAlmacenSalida, pedido.NodoOrigenId);
                MessageBox.Show(
                    this,
                    $"El paquete {pedido.Paquete.NumeroGuia} NO reside en {almacenSeleccionado.Id}.\n" +
                    $"Está en {pedido.NodoOrigenId}: el despacho se redirigió a ese almacén y se cargó su flota.",
                    "Almacén corregido automáticamente",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            if (_cmbVehiculoRuta.SelectedItem is not Vehiculo vehiculo)
                throw new InvalidOperationException("Seleccione una unidad de la flota de ese almacén.");

            ResultadoDespachoConsolidado r = _despachoRuta.DespacharConRuta(
                pedidoId,
                pedido.NodoOrigenId,
                vehiculo.Id,
                redirigirAlAlmacenCorrecto: true);

            MostrarResultadoConsolidado(r);
            _notificarCambioGlobal();
            MessageBox.Show(
                this,
                $"Camión {vehiculo.Id} de {r.AlmacenRealId} cargado con {r.PedidosCargados.Length} paquete(s).\n" +
                $"Omitidos por otro almacén: {r.PedidosOmitidosOtroAlmacen.Length} · por capacidad: {r.PedidosOmitidosCapacidad.Length}.",
                "Despacho consolidado",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (LogisticaException ex)
        {
            MessageBox.Show(this, ex.Message, "No se pudo despachar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Error de despacho", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void MostrarResultadoConsolidado(ResultadoDespachoConsolidado r)
    {
        _txtHojaRuta.Text = r.HojaDeRutaConsolidada;
        _txtHojaRuta.SelectionStart = 0;

        _gridEntregasRuta.Rows.Clear();
        EntregaParada[] entregas = _despachoRuta.ObtenerEntregasPorParada(r.Ruta, r.PedidosCargados);
        NodoDistribucion[] nodos = r.Ruta.SecuenciaNodos;
        for (int i = 0; i < nodos.Length; i++)
        {
            if (i == 0)
            {
                _gridEntregasRuta.Rows.Add("0 · origen", nodos[0].Id, nodos[0].Tipo.Etiqueta(), "—", "Carga inicial", "—", "—",
                    $"{r.PedidosCargados.Length} paquete(s) en {r.AlmacenRealId}");
                continue;
            }

            int entregasParada = 0;
            for (int k = 0; k < entregas.Length; k++)
            {
                EntregaParada e = entregas[k];
                if (e.IndiceParada != i)
                    continue;
                entregasParada++;
                _gridEntregasRuta.Rows.Add(
                    i, e.Nodo.Id, e.Nodo.Tipo.Etiqueta(), e.Pedido.Paquete.NumeroGuia, e.Pedido.Id,
                    e.Pedido.Paquete.Servicio.ToString(), e.Pedido.Paquete.PesoKg.ToString("F2"), e.Pedido.Paquete.PrioridadCompuesta);
            }
            if (entregasParada == 0)
                _gridEntregasRuta.Rows.Add(i, nodos[i].Id, nodos[i].Tipo.Etiqueta(), "—", "Solo tránsito", "—", "—", "—");
        }

        _gridCargaRuta.Rows.Clear();
        for (int i = 0; i < r.PedidosCargados.Length; i++)
        {
            Pedido p = r.PedidosCargados[i];
            _gridCargaRuta.Rows.Add(p.Id, p.Paquete.NumeroGuia, p.Paquete.Servicio.ToString(), p.Paquete.PesoKg.ToString("F2"), p.NodoOrigenId, p.NodoDestinoId);
        }

        _gridOmitidos.Rows.Clear();
        for (int i = 0; i < r.PedidosOmitidosOtroAlmacen.Length; i++)
        {
            Pedido p = r.PedidosOmitidosOtroAlmacen[i];
            _gridOmitidos.Rows.Add("Otro almacén", p.Id, p.Paquete.NumeroGuia, p.NodoOrigenId, p.NodoDestinoId, p.Paquete.PesoKg.ToString("F2"));
        }
        for (int i = 0; i < r.PedidosOmitidosCapacidad.Length; i++)
        {
            Pedido p = r.PedidosOmitidosCapacidad[i];
            _gridOmitidos.Rows.Add("Capacidad", p.Id, p.Paquete.NumeroGuia, p.NodoOrigenId, p.NodoDestinoId, p.Paquete.PesoKg.ToString("F2"));
        }
    }

    private void AsignarSiguienteAVehiculo()
    {
        try
        {
            if (_cmbVehiculos.SelectedItem is not Vehiculo vehiculo)
                throw new InvalidOperationException("Seleccione una unidad de la flota.");

            Pedido asignado = _almacen.DespacharSiguienteAVehiculo(vehiculo.Id);
            _notificarCambioGlobal();
            MessageBox.Show(
                this,
                $"Guía {asignado.Paquete.NumeroGuia} ({asignado.Paquete.Servicio}) asignada al vehículo {vehiculo.Id} de {vehiculo.AlmacenId}, sin ruta consolidada.",
                "Asignación directa",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "No se pudo asignar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RevertirUltimaOperacion()
    {
        try
        {
            TrazaOperacion revertida = _almacen.RevertirUltimaOperacion();
            _notificarCambioGlobal();
            MessageBox.Show(
                this,
                $"Operación revertida (LIFO): {revertida.TipoOperacion}\n{revertida.Descripcion}",
                "Rollback completado",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Pila de auditoría vacía", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Refresca la cola, los almacenes, las flotas por almacén, la ruta seleccionada y la pila LIFO.
    /// </summary>
    public void RefrescarDatos()
    {
        string? pedidoPrevio = PedidoSeleccionadoId();

        _gridCola.Rows.Clear();
        Pedido[] cola = _almacen.ObtenerColaPrioridadOrdenada();
        for (int i = 0; i < cola.Length; i++)
        {
            Pedido p = cola[i];
            int fila = _gridCola.Rows.Add(
                i + 1,
                p.Id,
                p.Paquete.NumeroGuia,
                p.NodoOrigenId,
                p.Paquete.Servicio.ToString(),
                p.Paquete.NivelUrgencia,
                p.Paquete.PesoKg.ToString("F2"),
                p.Paquete.PrioridadCompuesta);

            if (p.Paquete.Servicio == TipoServicio.Express)
                _gridCola.Rows[fila].DefaultCellStyle.BackColor = TemaVisual.AmbarSuave;
        }
        if (pedidoPrevio is not null)
            SeleccionarFilaCola(pedidoPrevio);
        if (_gridCola.Rows.Count > 0 && _gridCola.CurrentRow is null)
            _gridCola.CurrentCell = _gridCola.Rows[0].Cells[0];

        // Almacenes: se usan para la ruta y para la flota (cada almacén muestra solo sus camiones)
        string? almacenRutaPrevio = (_cmbAlmacenSalida.SelectedItem as NodoDistribucion)?.Id;
        string? almacenFlotaPrevio = (_cmbAlmacenFlota.SelectedItem as NodoDistribucion)?.Id;
        _cmbAlmacenSalida.Items.Clear();
        _cmbAlmacenFlota.Items.Clear();
        foreach (NodoDistribucion n in _ruteo.Grafo.ObtenerNodos())
        {
            if (n.Tipo != TipoNodo.Almacen)
                continue;
            _cmbAlmacenSalida.Items.Add(n);
            _cmbAlmacenFlota.Items.Add(n);
        }
        if (_cmbAlmacenSalida.Items.Count > 0)
            _cmbAlmacenSalida.SelectedIndex = Math.Max(0, IndiceDeNodo(_cmbAlmacenSalida, almacenRutaPrevio));
        if (_cmbAlmacenFlota.Items.Count > 0)
            _cmbAlmacenFlota.SelectedIndex = Math.Max(0, IndiceDeNodo(_cmbAlmacenFlota, almacenFlotaPrevio));

        RellenarVehiculosRuta();
        RellenarVehiculosFlota();

        _gridPila.Rows.Clear();
        TrazaOperacion[] trazas = _almacen.ObtenerTrazaAuditoria();
        _lblPilaEstado.Text = $"Tope de pila: {trazas.Length} operaciones reversibles";
        for (int i = 0; i < trazas.Length; i++)
        {
            TrazaOperacion t = trazas[i];
            int fila = _gridPila.Rows.Add(
                t.Id,
                t.TipoOperacion.ToString(),
                t.PedidoId,
                $"{t.EstadoAnterior} → {t.EstadoNuevo}",
                t.Descripcion);
            if (i == 0)
                _gridPila.Rows[fila].DefaultCellStyle.BackColor = Color.FromArgb(224, 242, 254);
        }

        ActualizarResumenPedidoSeleccionado();
    }

    /// <summary>
    /// Muestra en el selector de ruta solo los camiones del almacén de salida elegido.
    /// </summary>
    private void RellenarVehiculosRuta()
    {
        string? previo = (_cmbVehiculoRuta.SelectedItem as Vehiculo)?.Id;
        _cmbVehiculoRuta.Items.Clear();
        if (_cmbAlmacenSalida.SelectedItem is not NodoDistribucion almacen)
            return;

        foreach (Vehiculo v in _almacen.ObtenerFlotaPorAlmacen(almacen.Id))
            _cmbVehiculoRuta.Items.Add(v);
        if (_cmbVehiculoRuta.Items.Count > 0)
            _cmbVehiculoRuta.SelectedIndex = IndiceDeVehiculo(_cmbVehiculoRuta, previo);
    }

    /// <summary>
    /// Muestra en el selector de flota solo los camiones del almacén elegido y actualiza sus barras de carga.
    /// </summary>
    private void RellenarVehiculosFlota()
    {
        string? previo = (_cmbVehiculos.SelectedItem as Vehiculo)?.Id;
        _cmbVehiculos.Items.Clear();
        if (_cmbAlmacenFlota.SelectedItem is NodoDistribucion almacen)
        {
            foreach (Vehiculo v in _almacen.ObtenerFlotaPorAlmacen(almacen.Id))
                _cmbVehiculos.Items.Add(v);
        }
        if (_cmbVehiculos.Items.Count > 0)
            _cmbVehiculos.SelectedIndex = IndiceDeVehiculo(_cmbVehiculos, previo);
        ActualizarDetalleVehiculo();
    }

    private void ActualizarDetalleVehiculo()
    {
        _gridCargaVehiculo.Rows.Clear();
        if (_cmbVehiculos.SelectedItem is not Vehiculo v)
        {
            _lblInfoPeso.Text = "Sin unidad seleccionada";
            _lblInfoVolumen.Text = string.Empty;
            _pbPesoVehiculo.Value = 0;
            _pbVolumenVehiculo.Value = 0;
            return;
        }

        _lblInfoPeso.Text = $"Carga peso: {v.CargaActualKg:F2} / {v.CapacidadMaximaKg:F1} kg ({v.PorcentajeUsoPeso:F1}%)";
        _pbPesoVehiculo.Value = (int)Math.Clamp(v.PorcentajeUsoPeso, 0, 100);
        _lblInfoVolumen.Text = $"Volumen: {v.VolumenActualM3:F2} / {v.CapacidadMaximaM3:F1} m³ ({v.PorcentajeUsoVolumen:F1}%)";
        _pbVolumenVehiculo.Value = (int)Math.Clamp(v.PorcentajeUsoVolumen, 0, 100);

        Pedido[] asignados = v.ObtenerPedidosAsignados();
        for (int i = 0; i < asignados.Length; i++)
        {
            Pedido p = asignados[i];
            _gridCargaVehiculo.Rows.Add(p.Id, p.Paquete.NumeroGuia, p.Paquete.Servicio.ToString(), p.Paquete.PesoKg.ToString("F2"), p.NodoDestinoId);
        }
    }

    private void SeleccionarFilaCola(string pedidoId)
    {
        for (int i = 0; i < _gridCola.Rows.Count; i++)
        {
            if (_gridCola.Rows[i].Cells["Pedido"].Value?.ToString() == pedidoId)
            {
                _gridCola.ClearSelection();
                _gridCola.Rows[i].Selected = true;
                _gridCola.CurrentCell = _gridCola.Rows[i].Cells[0];
                return;
            }
        }
    }

    private static void SeleccionarPorId(ComboBox cmb, string id)
    {
        int idx = IndiceDeNodo(cmb, id);
        if (idx >= 0 && idx < cmb.Items.Count)
            cmb.SelectedIndex = idx;
    }

    private static int IndiceDeNodo(ComboBox cmb, string? id)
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

    private static int IndiceDeVehiculo(ComboBox cmb, string? id)
    {
        if (!string.IsNullOrEmpty(id))
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (cmb.Items[i] is Vehiculo v && v.Id == id)
                    return i;
            }
        }
        return 0;
    }
}
