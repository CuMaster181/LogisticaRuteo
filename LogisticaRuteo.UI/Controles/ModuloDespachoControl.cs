using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Services.Servicios;
using LogisticaRuteo.UI.Tema;

namespace LogisticaRuteo.UI.Controles;

/// <summary>
/// Módulo 2: Cola de Prioridad (Binary Heap), Asignación de Carga a Flota Vehicular
/// y Pila Transaccional de Auditoría con Reversión (Undo / Rollback).
/// </summary>
public sealed class ModuloDespachoControl : UserControl
{
    private readonly ServicioAlmacenDespacho _almacen;
    private readonly Action _notificarCambioGlobal;

    private DataGridView _gridCola = null!;
    private DataGridView _gridPila = null!;
    private DataGridView _gridCargaVehiculo = null!;
    private ComboBox _cmbVehiculos = null!;
    private ProgressBar _pbPesoVehiculo = null!;
    private ProgressBar _pbVolumenVehiculo = null!;
    private Label _lblInfoPeso = null!;
    private Label _lblInfoVolumen = null!;
    private Label _lblPilaEstado = null!;

    /// <summary>
    /// Inicializa el módulo de despacho y auditoría.
    /// </summary>
    public ModuloDespachoControl(ServicioAlmacenDespacho almacen, Action notificarCambioGlobal)
    {
        _almacen = almacen;
        _notificarCambioGlobal = notificarCambioGlobal;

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
            ColumnCount = 2,
            RowCount = 2
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

        // 1. Cola de Prioridad (Arriba Izquierda)
        Panel cardCola = TemaVisual.CrearTarjeta("Cola de Prioridad en Vivo (ColaPrioridadHeap - Express sobre Estándar)");
        cardCola.Dock = DockStyle.Fill;
        cardCola.Margin = new Padding(0, 0, 10, 10);

        _gridCola = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridCola);
        _gridCola.Columns.Add("Orden", "#");
        _gridCola.Columns.Add("Pedido", "Pedido");
        _gridCola.Columns.Add("Guia", "Guía");
        _gridCola.Columns.Add("Servicio", "Servicio");
        _gridCola.Columns.Add("Urgencia", "Urg.");
        _gridCola.Columns.Add("Peso", "Peso (kg)");
        _gridCola.Columns.Add("Puntaje", "Prioridad");
        _gridCola.Columns["Orden"]!.Width = 40;
        _gridCola.Columns["Urgencia"]!.Width = 48;
        cardCola.Controls.Add(_gridCola);
        _gridCola.BringToFront();

        // 2. Asignación a Vehículo (Abajo Izquierda)
        Panel cardFlota = TemaVisual.CrearTarjeta("Asignación de Carga a Flota Vehicular");
        cardFlota.Dock = DockStyle.Fill;
        cardFlota.Margin = new Padding(0, 0, 10, 0);

        var flotaPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 148,
            ColumnCount = 2,
            RowCount = 4
        };
        flotaPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        flotaPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

        _cmbVehiculos = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbVehiculos.SelectedIndexChanged += (_, _) => ActualizarDetalleVehiculo();

        Button btnDespachar = TemaVisual.CrearBoton("Asignar Siguiente al Vehículo", TemaVisual.CianPrimario);
        btnDespachar.Dock = DockStyle.Fill;
        btnDespachar.Margin = new Padding(8, 0, 0, 0);
        btnDespachar.Click += (_, _) => AsignarSiguienteAVehiculo();

        _lblInfoPeso = new Label { Text = "Peso: 0 / 0 kg", Font = TemaVisual.FuentePequena, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft };
        _pbPesoVehiculo = new ProgressBar { Dock = DockStyle.Fill, Height = 18 };
        _lblInfoVolumen = new Label { Text = "Volumen: 0 / 0 m³", Font = TemaVisual.FuentePequena, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft };
        _pbVolumenVehiculo = new ProgressBar { Dock = DockStyle.Fill, Height = 18 };

        flotaPanel.Controls.Add(_cmbVehiculos, 0, 0);
        flotaPanel.Controls.Add(btnDespachar, 1, 0);
        flotaPanel.Controls.Add(_lblInfoPeso, 0, 1);
        flotaPanel.SetColumnSpan(_lblInfoPeso, 2);
        flotaPanel.Controls.Add(_pbPesoVehiculo, 0, 2);
        flotaPanel.SetColumnSpan(_pbPesoVehiculo, 2);
        flotaPanel.Controls.Add(_lblInfoVolumen, 0, 3);
        flotaPanel.Controls.Add(_pbVolumenVehiculo, 1, 3);

        _gridCargaVehiculo = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridCargaVehiculo);
        _gridCargaVehiculo.Columns.Add("Pedido", "Pedido");
        _gridCargaVehiculo.Columns.Add("Guia", "Guía");
        _gridCargaVehiculo.Columns.Add("Servicio", "Servicio");
        _gridCargaVehiculo.Columns.Add("Peso", "Peso (kg)");
        _gridCargaVehiculo.Columns.Add("Destino", "Destino");

        cardFlota.Controls.Add(_gridCargaVehiculo);
        cardFlota.Controls.Add(flotaPanel);
        _gridCargaVehiculo.BringToFront();

        // 3. Pila de Auditoría y Rollback (Derecha, ocupa 2 filas)
        Panel cardPila = TemaVisual.CrearTarjeta("Pila de Auditoría Transaccional (PilaEnlazada LIFO)");
        cardPila.Dock = DockStyle.Fill;

        _lblPilaEstado = new Label
        {
            Text = "Tope de pila: 0 operaciones",
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = TemaVisual.PizarraMedio,
            Dock = DockStyle.Top,
            Height = 24
        };

        _gridPila = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridPila);
        _gridPila.Columns.Add("Traza", "ID Traza");
        _gridPila.Columns.Add("Op", "Operación");
        _gridPila.Columns.Add("Pedido", "Pedido");
        _gridPila.Columns.Add("Transicion", "Cambio Estado");
        _gridPila.Columns.Add("Detalle", "Detalle");
        _gridPila.Columns["Traza"]!.Width = 78;

        Button btnRevertir = TemaVisual.CrearBoton("Revertir Última Operación (Undo / Rollback)", TemaVisual.Carmesi);
        btnRevertir.Dock = DockStyle.Bottom;
        btnRevertir.Height = 38;
        btnRevertir.Click += (_, _) => RevertirUltimaOperacion();

        cardPila.Controls.Add(_gridPila);
        cardPila.Controls.Add(_lblPilaEstado);
        cardPila.Controls.Add(btnRevertir);
        _gridPila.BringToFront();

        layout.Controls.Add(cardCola, 0, 0);
        layout.Controls.Add(cardFlota, 0, 1);
        layout.Controls.Add(cardPila, 1, 0);
        layout.SetRowSpan(cardPila, 2);
        Controls.Add(layout);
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
                $"Guía {asignado.Paquete.NumeroGuia} ({asignado.Paquete.Servicio}) asignada al vehículo {vehiculo.Id}.",
                "Despacho Exitoso",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "No se pudo despachar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RevertirUltimaOperacion()
    {
        try
        {
            TrazaOperacion revertida = _almacen.RevertirUltimaOperacion();
            _notificarCambioGlobal();
            MessageBox.Show(
                $"Operación revertida (LIFO): {revertida.TipoOperacion}\n{revertida.Descripcion}",
                "Rollback Completado",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pila de Auditoría Vacía", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Refresca la cola de prioridad, flota vehicular y pila LIFO.
    /// </summary>
    public void RefrescarDatos()
    {
        // Cola de prioridad
        _gridCola.Rows.Clear();
        Pedido[] cola = _almacen.ObtenerColaPrioridadOrdenada();
        for (int i = 0; i < cola.Length; i++)
        {
            Pedido p = cola[i];
            int rowIdx = _gridCola.Rows.Add(
                i + 1,
                p.Id,
                p.Paquete.NumeroGuia,
                p.Paquete.Servicio.ToString(),
                p.Paquete.NivelUrgencia,
                p.Paquete.PesoKg.ToString("F2"),
                p.Paquete.PrioridadCompuesta);

            if (p.Paquete.Servicio == TipoServicio.Express)
                _gridCola.Rows[rowIdx].DefaultCellStyle.BackColor = TemaVisual.AmbarSuave;
        }

        // Flota
        string? seleccionadoId = (_cmbVehiculos.SelectedItem as Vehiculo)?.Id;
        _cmbVehiculos.Items.Clear();
        Vehiculo[] flota = _almacen.ObtenerFlota();
        int idxSeleccion = 0;
        for (int i = 0; i < flota.Length; i++)
        {
            _cmbVehiculos.Items.Add(flota[i]);
            if (seleccionadoId is not null && flota[i].Id == seleccionadoId)
                idxSeleccion = i;
        }
        if (_cmbVehiculos.Items.Count > 0)
            _cmbVehiculos.SelectedIndex = idxSeleccion;
        ActualizarDetalleVehiculo();

        // Pila LIFO
        _gridPila.Rows.Clear();
        TrazaOperacion[] trazas = _almacen.ObtenerTrazaAuditoria();
        _lblPilaEstado.Text = $"Tope de pila: {trazas.Length} operaciones reversibles";
        for (int i = 0; i < trazas.Length; i++)
        {
            TrazaOperacion t = trazas[i];
            int r = _gridPila.Rows.Add(
                t.Id,
                t.TipoOperacion.ToString(),
                t.PedidoId,
                $"{t.EstadoAnterior} -> {t.EstadoNuevo}",
                t.Descripcion);
            if (i == 0)
                _gridPila.Rows[r].DefaultCellStyle.BackColor = Color.FromArgb(224, 242, 254);
        }
    }

    private void ActualizarDetalleVehiculo()
    {
        _gridCargaVehiculo.Rows.Clear();
        if (_cmbVehiculos.SelectedItem is not Vehiculo v)
            return;

        _lblInfoPeso.Text = $"Carga Peso: {v.CargaActualKg:F2} / {v.CapacidadMaximaKg:F1} kg ({v.PorcentajeUsoPeso:F1}%)";
        _pbPesoVehiculo.Value = (int)Math.Clamp(v.PorcentajeUsoPeso, 0, 100);

        _lblInfoVolumen.Text = $"Volumen: {v.VolumenActualM3:F2} / {v.CapacidadMaximaM3:F1} m³ ({v.PorcentajeUsoVolumen:F1}%)";
        _pbVolumenVehiculo.Value = (int)Math.Clamp(v.PorcentajeUsoVolumen, 0, 100);

        foreach (Pedido p in v.ObtenerPedidosAsignados())
        {
            _gridCargaVehiculo.Rows.Add(
                p.Id,
                p.Paquete.NumeroGuia,
                p.Paquete.Servicio.ToString(),
                p.Paquete.PesoKg.ToString("F2"),
                p.NodoDestinoId);
        }
    }
}
