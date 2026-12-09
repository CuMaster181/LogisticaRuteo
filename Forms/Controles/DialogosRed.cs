using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Forms.Tema;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Diálogos modales pequeños para completar la edición de la red desde el lienzo.
/// </summary>
internal static class DialogosRed
{
    private static readonly TipoNodo[] TiposNodo =
    [
        TipoNodo.Almacen,
        TipoNodo.CentroClasificacion,
        TipoNodo.CentroDistribucion,
        TipoNodo.PuntoRecogida
    ];

    /// <summary>
    /// Pide identificador, nombre y nivel del nuevo vértice colocado en el lienzo.
    /// </summary>
    public static bool PedirNodo(IWin32Window owner, string idSugerido, out string id, out string nombre, out TipoNodo tipo)
    {
        string resId = string.Empty;
        string resNombre = string.Empty;
        TipoNodo resTipo = TipoNodo.PuntoRecogida;
        bool aceptado = false;

        using Form form = CrearFormulario("Nuevo vértice de la red", 3);
        var txtId = new TextBox { Dock = DockStyle.Fill, Text = idSugerido, Font = TemaVisual.FuenteNormal };
        var txtNombre = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Ej. Punto Recogida Norte", Font = TemaVisual.FuenteNormal };
        var cmbTipo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = TemaVisual.FuenteNormal };
        cmbTipo.Items.AddRange(TiposNodo.Select(t => t.Etiqueta()).ToArray());
        cmbTipo.SelectedIndex = 3;

        var tabla = CrearTabla(3);
        AgregarFila(tabla, 0, "ID del vértice:", txtId);
        AgregarFila(tabla, 1, "Nombre:", txtNombre);
        AgregarFila(tabla, 2, "Nivel de la red:", cmbTipo);

        var btnAceptar = TemaVisual.CrearBoton("Crear vértice", TemaVisual.Esmeralda);
        var btnCancelar = TemaVisual.CrearBoton("Cancelar", TemaVisual.PizarraMedio);
        btnAceptar.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(txtId.Text) || string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show(form, "El ID y el nombre son obligatorios.", "Datos incompletos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            resId = txtId.Text.Trim().ToUpperInvariant();
            resNombre = txtNombre.Text.Trim();
            resTipo = TiposNodo[Math.Max(0, cmbTipo.SelectedIndex)];
            aceptado = true;
            form.DialogResult = DialogResult.OK;
        };
        btnCancelar.Click += (_, _) => { form.DialogResult = DialogResult.Cancel; };

        AgregarPie(form, tabla, btnAceptar, btnCancelar);
        DialogResult resultado = form.ShowDialog(owner);

        id = resId;
        nombre = resNombre;
        tipo = resTipo;
        return aceptado && resultado == DialogResult.OK;
    }

    /// <summary>
    /// Pide la distancia (km) de una arista nueva entre dos vértices.
    /// </summary>
    public static bool PedirArista(IWin32Window owner, string origen, string destino, double sugerido, out double km)
    {
        double resKm = 0;
        bool aceptado = false;

        using Form form = CrearFormulario("Nueva arista", 2);
        var numKm = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1,
            Maximum = 5000,
            DecimalPlaces = 1,
            Increment = 5,
            Value = (decimal)Math.Clamp(sugerido, 1, 5000),
            Font = TemaVisual.FuenteNormal
        };

        var tabla = CrearTabla(2);
        AgregarFila(tabla, 0, "Tramo:", new Label { Text = $"{origen}  ↔  {destino}", AutoSize = true, Font = TemaVisual.FuenteSubtitulo, Anchor = AnchorStyles.Left });
        AgregarFila(tabla, 1, "Distancia (km):", numKm);

        var btnAceptar = TemaVisual.CrearBoton("Crear arista", TemaVisual.CianPrimario);
        var btnCancelar = TemaVisual.CrearBoton("Cancelar", TemaVisual.PizarraMedio);
        btnAceptar.Click += (_, _) =>
        {
            resKm = (double)numKm.Value;
            aceptado = true;
            form.DialogResult = DialogResult.OK;
        };
        btnCancelar.Click += (_, _) => { form.DialogResult = DialogResult.Cancel; };

        AgregarPie(form, tabla, btnAceptar, btnCancelar);
        DialogResult resultado = form.ShowDialog(owner);

        km = resKm;
        return aceptado && resultado == DialogResult.OK;
    }

    /// <summary>
    /// Pide el nodo que recibirá los destinos de un vértice que se va a eliminar.
    /// </summary>
    public static bool PedirReemplazo(IWin32Window owner, string idEliminado, int paquetes, NodoDistribucion[] candidatos, out string idReemplazo)
    {
        string resId = string.Empty;
        bool aceptado = false;

        using Form form = CrearFormulario("Reasignar destinos", 3);
        var cmb = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = TemaVisual.FuenteNormal };
        cmb.Items.AddRange(candidatos);
        if (cmb.Items.Count > 0)
            cmb.SelectedIndex = 0;

        var aviso = new Label
        {
            Text = $"{paquetes} paquete(s) activo(s) tienen como destino '{idEliminado}'. " +
                   "Seleccione el nodo que los recibirá; el vértice se eliminará después.",
            Dock = DockStyle.Fill,
            Font = TemaVisual.FuenteNormal,
            ForeColor = TemaVisual.TextoPrincipal
        };

        var tabla = CrearTabla(2, alturaFila: 56);
        tabla.Controls.Add(aviso, 0, 0);
        tabla.SetColumnSpan(aviso, 2);
        AgregarFila(tabla, 1, "Nodo de reemplazo:", cmb);

        var btnAceptar = TemaVisual.CrearBoton("Reasignar y eliminar", TemaVisual.Carmesi);
        var btnCancelar = TemaVisual.CrearBoton("Cancelar", TemaVisual.PizarraMedio);
        btnAceptar.Click += (_, _) =>
        {
            if (cmb.SelectedItem is not NodoDistribucion seleccionado)
            {
                MessageBox.Show(form, "No hay un nodo de reemplazo disponible.", "Reasignación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            resId = seleccionado.Id;
            aceptado = true;
            form.DialogResult = DialogResult.OK;
        };
        btnCancelar.Click += (_, _) => { form.DialogResult = DialogResult.Cancel; };

        AgregarPie(form, tabla, btnAceptar, btnCancelar);
        DialogResult resultado = form.ShowDialog(owner);

        idReemplazo = resId;
        return aceptado && resultado == DialogResult.OK;
    }

    private static Form CrearFormulario(string titulo, int filas)
    {
        return new Form
        {
            Text = titulo,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            ClientSize = new Size(480, (filas * 42) + 110),
            Font = TemaVisual.FuenteNormal,
            BackColor = Color.White
        };
    }

    private static TableLayoutPanel CrearTabla(int filas, int alturaFila = 42)
    {
        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = filas + 1,
            Padding = new Padding(18, 16, 18, 10)
        };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < filas; i++)
            tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, alturaFila));
        tabla.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        return tabla;
    }

    private static void AgregarFila(TableLayoutPanel tabla, int fila, string etiqueta, Control control)
    {
        var lbl = new Label
        {
            Text = etiqueta,
            Font = TemaVisual.FuenteNormal,
            ForeColor = TemaVisual.TextoPrincipal,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        control.Margin = new Padding(0, 4, 0, 4);
        tabla.Controls.Add(lbl, 0, fila);
        tabla.Controls.Add(control, 1, fila);
    }

    private static void AgregarPie(Form form, TableLayoutPanel tabla, Button aceptar, Button cancelar)
    {
        var pie = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 6, 0, 0)
        };
        pie.Controls.Add(aceptar);
        pie.Controls.Add(cancelar);

        int fila = tabla.RowCount - 1;
        tabla.Controls.Add(pie, 0, fila);
        tabla.SetColumnSpan(pie, 2);

        form.Controls.Add(tabla);
        form.AcceptButton = aceptar;
        form.CancelButton = cancelar;
    }
}
