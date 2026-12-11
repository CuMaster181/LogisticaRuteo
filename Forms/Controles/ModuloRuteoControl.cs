using System.Drawing;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Forms.Tema;
using LogisticaRuteo.Services.Servicios;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Módulo 4: red logística de 4 niveles con edición libre en el lienzo (crear / mover / eliminar vértices y aristas),
/// cálculo de Dijkstra con hoja de ruta, traza paso a paso y matriz de adyacencia.
/// </summary>
public sealed class ModuloRuteoControl : UserControl
{
    private readonly ServicioRuteoLogistico _ruteo;
    private readonly ServicioEdicionRed _edicion;
    private readonly ServicioDespachoRuta _despachoRuta;
    private readonly ServicioAlmacenDespacho _almacen;
    private DataGridView _gridCarros = null!;
    private ComboBox _cmbVehiculoEntrega = null!;
    private TabPage _tabCarros = null!;
    private Button _btnEntregar = null!;
    private DataGridView _gridEntregados = null!;
    private readonly Action _notificarCambioGlobal;

    private readonly ModoEdicionRed[] _modos =
    [
        ModoEdicionRed.Seleccionar,
        ModoEdicionRed.ColocarVertice,
        ModoEdicionRed.CrearArista,
        ModoEdicionRed.EliminarElemento
    ];

    private readonly string[] _instrucciones =
    [
        "Clic en un vértice o arista para seleccionarlo; arrastre un vértice para reposicionarlo.",
        "Clic en un punto libre del lienzo para colocar un nuevo vértice en esas coordenadas.",
        "Clic en el nodo origen y luego en el nodo destino; después indique la distancia.",
        "Clic sobre un vértice o arista para eliminarlo (las aristas incidentes se retiran en cascada)."
    ];

    private LienzoGrafo _lienzo = null!;
    private ComboBox _cmbOrigen = null!;
    private ComboBox _cmbDestino = null!;
    private Label _lblResumen = null!;
    private Label _lblEstadoLienzo = null!;
    private Label _lblSeleccion = null!;
    private Button _btnEliminarSeleccion = null!;
    private TextBox _txtHojaRuta = null!;
    private DataGridView _gridTraza = null!;
    private DataGridView _gridMatriz = null!;
    private DataGridView _gridEntregas = null!;
    private Button _btnCalcular = null!;
    private string? _origenArista;
    private int _contadorNodo = 1;
    private RadioButton? _radioInicial;

    /// <summary>
    /// Inicializa el módulo de red y ruteo sobre los servicios compartidos.
    /// </summary>
    public ModuloRuteoControl(
        ServicioRuteoLogistico ruteo,
        ServicioEdicionRed edicion,
        ServicioDespachoRuta despachoRuta,
        ServicioAlmacenDespacho almacen,
        Action notificarCambioGlobal)
    {
        _ruteo = ruteo;
        _almacen = almacen;
        _edicion = edicion;
        _despachoRuta = despachoRuta;
        _notificarCambioGlobal = notificarCambioGlobal;

        BackColor = TemaVisual.FondoContenido;
        Dock = DockStyle.Fill;
        ConstruirInterfaz();
        TemaVisual.ConfigurarModulo(this, new Size(1180, 820));
        RefrescarDatos();
        if (_radioInicial is not null)
            _radioInicial.Checked = true;
        else
            CambiarModo(ModoEdicionRed.Seleccionar);
    }

    private void ConstruirInterfaz()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(14) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // ----- Columna izquierda: cálculo, lienzo y edición -----
        var izquierda = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, 12, 0) };
        izquierda.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));

        Panel cardCalc = TemaVisual.CrearTarjeta("Cálculo de ruta óptima (Dijkstra + reconstrucción recursiva)", out Panel cuerpoCalc);
        cardCalc.Dock = DockStyle.Fill;
        cardCalc.Margin = new Padding(0, 0, 0, 10);
        var flowCalc = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 4, 0, 0) };
        _cmbOrigen = new ComboBox { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbDestino = new ComboBox { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        _btnCalcular = TemaVisual.CrearBoton("Calcular ruta óptima", TemaVisual.CianPrimario);
        _btnCalcular.Click += (_, _) => CalcularRuta();
        _cmbOrigen.SelectedIndexChanged += (_, _) => { RellenarVehiculosEntrega(); ValidarSeleccionActual(); };
        _cmbDestino.SelectedIndexChanged += (_, _) => ValidarSeleccionActual();
        _cmbVehiculoEntrega = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbVehiculoEntrega.SelectedIndexChanged += (_, _) => ActualizarBotonEntregar();
        _btnEntregar = TemaVisual.CrearBoton("Entregar paquetes de esta ruta", TemaVisual.Esmeralda);
        _btnEntregar.Enabled = false;
        _btnEntregar.Click += (_, _) => EntregarPaquetes();
        flowCalc.Controls.Add(new Label { Text = "Origen:", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
        flowCalc.Controls.Add(_cmbOrigen);
        flowCalc.Controls.Add(new Label { Text = "Destino:", AutoSize = true, Margin = new Padding(10, 8, 4, 0) });
        flowCalc.Controls.Add(_cmbDestino);
        flowCalc.Controls.Add(_btnCalcular);
        flowCalc.Controls.Add(new Label { Text = "Camión:", AutoSize = true, Margin = new Padding(10, 8, 4, 0) });
        flowCalc.Controls.Add(_cmbVehiculoEntrega);
        flowCalc.Controls.Add(_btnEntregar);
        cuerpoCalc.Controls.Add(flowCalc);

        Panel cardLienzo = TemaVisual.CrearTarjeta("Topología de la red logística (lienzo interactivo)", out Panel cuerpoLienzo);
        cardLienzo.Dock = DockStyle.Fill;
        cardLienzo.Margin = new Padding(0, 0, 0, 10);

        var tblLienzo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        tblLienzo.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        tblLienzo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tblLienzo.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));

        var flowModos = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 4, 0, 0) };
        string[] nombresModos = ["Mover / seleccionar", "Colocar vértice", "Crear arista", "Eliminar elemento"];
        for (int i = 0; i < nombresModos.Length; i++)
        {
            int indice = i;
            var radio = new RadioButton
            {
                Text = nombresModos[i],
                AutoSize = true,
                Font = TemaVisual.FuenteNormal,
                Margin = new Padding(0, 4, 16, 0),
                Cursor = Cursors.Hand
            };
            radio.CheckedChanged += (_, _) =>
            {
                if (radio.Checked)
                    CambiarModo(_modos[indice]);
            };
            flowModos.Controls.Add(radio);
            _radioInicial ??= radio;
        }

        _lienzo = new LienzoGrafo(_ruteo) { Dock = DockStyle.Fill };
        _lienzo.ClicEnVacio += AlClicVacio;
        _lienzo.ClicEnNodo += AlClicNodo;
        _lienzo.ClicEnArista += AlClicArista;
        _lienzo.NodoMovido += AlMoverNodo;

        _lblEstadoLienzo = TemaVisual.CrearEtiquetaEstado(string.Empty, TemaVisual.TextoSecundario, TemaVisual.FuentePequena);

        tblLienzo.Controls.Add(flowModos, 0, 0);
        tblLienzo.Controls.Add(_lienzo, 0, 1);
        tblLienzo.Controls.Add(_lblEstadoLienzo, 0, 2);
        cuerpoLienzo.Controls.Add(tblLienzo);

        Panel cardAcciones = TemaVisual.CrearTarjeta("Selección y edición de la red", out Panel cuerpoAcciones);
        cardAcciones.Dock = DockStyle.Fill;

        var tblAcciones = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        tblAcciones.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        tblAcciones.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var flowAcciones = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 4, 0, 0) };
        _lblSeleccion = new Label { Text = "Nada seleccionado.", AutoSize = true, Font = TemaVisual.FuenteNormal, Margin = new Padding(0, 8, 14, 0) };
        _btnEliminarSeleccion = TemaVisual.CrearBoton("Eliminar selección", TemaVisual.Carmesi);
        _btnEliminarSeleccion.Enabled = false;
        _btnEliminarSeleccion.Click += (_, _) => EliminarSeleccionActual();
        Button btnLimpiar = TemaVisual.CrearBoton("Limpiar selección", TemaVisual.PizarraMedio);
        btnLimpiar.Click += (_, _) => LimpiarSeleccion();
        flowAcciones.Controls.Add(_lblSeleccion);
        flowAcciones.Controls.Add(_btnEliminarSeleccion);
        flowAcciones.Controls.Add(btnLimpiar);

        var lblAyuda = TemaVisual.CrearEtiquetaEstado(
            "Consejo: en 'Mover / seleccionar' arrastre los vértices para reposicionarlos. Los vértices con paquetes " +
            "almacenados no se pueden eliminar; si tienen destinos, se reasignan a un nodo que usted elija.",
            TemaVisual.TextoSecundario, TemaVisual.FuentePequena);

        tblAcciones.Controls.Add(flowAcciones, 0, 0);
        tblAcciones.Controls.Add(lblAyuda, 0, 1);
        cuerpoAcciones.Controls.Add(tblAcciones);

        izquierda.Controls.Add(cardCalc, 0, 0);
        izquierda.Controls.Add(cardLienzo, 0, 1);
        izquierda.Controls.Add(cardAcciones, 0, 2);

        // ----- Columna derecha: resultados -----
        Panel cardResultados = TemaVisual.CrearTarjeta("Hoja de ruta, traza de Dijkstra y matriz de adyacencia", out Panel cuerpoResultados);
        cardResultados.Dock = DockStyle.Fill;

        var tblResultados = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        tblResultados.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        tblResultados.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _lblResumen = TemaVisual.CrearEtiquetaEstado(
            "Seleccione origen y destino y presione 'Calcular ruta óptima'.",
            TemaVisual.CianPrimario,
            new Font("Segoe UI", 9.5F, FontStyle.Bold));

        var pestanas = new TabControl { Dock = DockStyle.Fill, Font = TemaVisual.FuenteNormal };
        pestanas.SelectedIndexChanged += (_, _) => ActualizarTablasEntregas();

        var tabHoja = new TabPage("Hoja de ruta recursiva");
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

        var tabTraza = new TabPage("Traza Dijkstra (paso a paso)");
        _gridTraza = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridTraza);
        _gridTraza.Columns.Add("Iter", "Iter.");
        _gridTraza.Columns.Add("Nodo", "Nodo actual");
        _gridTraza.Columns.Add("Dist", "Dist. acum. (km)");
        _gridTraza.Columns.Add("Visitados", "Visitados");
        _gridTraza.Columns.Add("Distancias", "Vector de distancias");
        _gridTraza.Columns["Iter"]!.FillWeight = 40;
        _gridTraza.Columns["Dist"]!.FillWeight = 70;
        tabTraza.Controls.Add(_gridTraza);

        var tabEntregas = new TabPage("Paquetes a entregar por parada");
        _gridEntregas = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridEntregas);
        _gridEntregas.Columns.Add("Parada", "Parada");
        _gridEntregas.Columns.Add("Vertice", "Vértice");
        _gridEntregas.Columns.Add("Nivel", "Nivel");
        _gridEntregas.Columns.Add("Guia", "Guía");
        _gridEntregas.Columns.Add("Pedido", "Pedido");
        _gridEntregas.Columns.Add("Servicio", "Servicio");
        _gridEntregas.Columns.Add("Peso", "Peso (kg)");
        _gridEntregas.Columns.Add("Prioridad", "Prioridad");
        _gridEntregas.Columns["Parada"]!.FillWeight = 50;
        tabEntregas.Controls.Add(_gridEntregas);

        var tabMatriz = new TabPage("Matriz de adyacencia");
        _gridMatriz = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridMatriz);
        // Ancho fijo por columna: la matriz no se comprime y los barras de desplazamiento muestran todos los vértices
        _gridMatriz.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        tabMatriz.Controls.Add(_gridMatriz);

        pestanas.TabPages.Add(tabHoja);
        pestanas.TabPages.Add(tabTraza);
        pestanas.TabPages.Add(tabEntregas);
        var tabCarros = new TabPage("Carros con carga para entregar");
        _tabCarros = tabCarros;
        _gridCarros = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridCarros);
        _gridCarros.Columns.Add("Vehiculo", "Vehículo");
        _gridCarros.Columns.Add("Almacen", "Almacén");
        _gridCarros.Columns.Add("Modelo", "Modelo");
        _gridCarros.Columns.Add("Peso", "Peso cargado / máx. (kg)");
        _gridCarros.Columns.Add("Volumen", "Volumen / máx. (m³)");
        _gridCarros.Columns.Add("Cantidad", "Paquetes");
        _gridCarros.Columns.Add("Guias", "Guías a bordo");
        _gridCarros.Columns["Guias"]!.FillWeight = 180;
        tabCarros.Controls.Add(_gridCarros);

        var tabEntregados = new TabPage("Pedidos entregados");
        _gridEntregados = new DataGridView { Dock = DockStyle.Fill };
        TemaVisual.EstilizarGrid(_gridEntregados);
        _gridEntregados.Columns.Add("Guia", "Guía");
        _gridEntregados.Columns.Add("Pedido", "Pedido");
        _gridEntregados.Columns.Add("Origen", "Almacén origen");
        _gridEntregados.Columns.Add("Destino", "Nodo destino");
        _gridEntregados.Columns.Add("Vehiculo", "Vehículo que entregó");
        _gridEntregados.Columns.Add("Estado", "Estado");
        tabEntregados.Controls.Add(_gridEntregados);

        pestanas.TabPages.Add(tabMatriz);
        pestanas.TabPages.Add(tabCarros);
        pestanas.TabPages.Add(tabEntregados);

        tblResultados.Controls.Add(_lblResumen, 0, 0);
        tblResultados.Controls.Add(pestanas, 0, 1);
        cuerpoResultados.Controls.Add(tblResultados);

        layout.Controls.Add(izquierda, 0, 0);
        layout.Controls.Add(cardResultados, 1, 0);
        Controls.Add(layout);
    }

    // ================= Modos y selección =================

    private void CambiarModo(ModoEdicionRed modo)
    {
        _origenArista = null;
        _lienzo.Modo = modo;
        _lienzo.NodoSeleccionado = null;
        _lienzo.AristaSeleccionada = null;
        _lblEstadoLienzo.Text = _instrucciones[(int)modo];
        ActualizarEstadoSeleccion();
    }

    private void LimpiarSeleccion()
    {
        _origenArista = null;
        _lienzo.NodoSeleccionado = null;
        _lienzo.AristaSeleccionada = null;
        ActualizarEstadoSeleccion();
    }

    private void ActualizarEstadoSeleccion()
    {
        if (_lienzo.NodoSeleccionado is { } nodo)
        {
            _lblSeleccion.Text = $"Vértice seleccionado: {nodo}";
            _btnEliminarSeleccion.Enabled = true;
        }
        else if (_lienzo.AristaSeleccionada is { } arista)
        {
            _lblSeleccion.Text = $"Arista seleccionada: {arista.Origen} ↔ {arista.Destino}";
            _btnEliminarSeleccion.Enabled = true;
        }
        else
        {
            _lblSeleccion.Text = "Nada seleccionado.";
            _btnEliminarSeleccion.Enabled = false;
        }
    }

    private void EliminarSeleccionActual()
    {
        if (_lienzo.NodoSeleccionado is { } nodo)
            EliminarVertice(nodo);
        else if (_lienzo.AristaSeleccionada is { } arista)
            EliminarArista(arista.Origen, arista.Destino);
    }

    private void AlClicVacio(PointF punto)
    {
        if (_lienzo.Modo == ModoEdicionRed.ColocarVertice)
            CrearVertice(punto);
        else
            LimpiarSeleccion();
    }

    private void AlClicNodo(string id)
    {
        switch (_lienzo.Modo)
        {
            case ModoEdicionRed.Seleccionar:
                _lienzo.AristaSeleccionada = null;
                _lienzo.NodoSeleccionado = id;
                ActualizarEstadoSeleccion();
                break;

            case ModoEdicionRed.CrearArista:
                ProcesarClicCrearArista(id);
                break;

            case ModoEdicionRed.EliminarElemento:
                EliminarVertice(id);
                break;
        }
    }

    private void AlClicArista(string origen, string destino)
    {
        switch (_lienzo.Modo)
        {
            case ModoEdicionRed.Seleccionar:
                _lienzo.NodoSeleccionado = null;
                _lienzo.AristaSeleccionada = (origen, destino);
                ActualizarEstadoSeleccion();
                break;

            case ModoEdicionRed.EliminarElemento:
                EliminarArista(origen, destino);
                break;
        }
    }

    private void AlMoverNodo(string id)
    {
        _lienzo.Ruta = null;
        _lblEstadoLienzo.Text = $"Vértice {id} reposicionado. Recalcule la ruta si es necesario.";
    }

    private void ProcesarClicCrearArista(string id)
    {
        if (_origenArista is null)
        {
            _origenArista = id;
            _lienzo.NodoSeleccionado = id;
            _lblEstadoLienzo.Text = $"Origen: {id}. Ahora haga clic en el nodo destino.";
            ActualizarEstadoSeleccion();
            return;
        }

        if (string.Equals(_origenArista, id, StringComparison.OrdinalIgnoreCase))
        {
            LimpiarSeleccion();
            _lblEstadoLienzo.Text = "Creación de arista cancelada.";
            return;
        }

        string origen = _origenArista;
        LimpiarSeleccion();
        CrearArista(origen, id);
    }

    // ================= Operaciones de edición =================

    private void CrearVertice(PointF norm)
    {
        string idSugerido = $"NOD-{_contadorNodo:D2}";
        while (_ruteo.ObtenerNodo(idSugerido) is not null)
        {
            _contadorNodo++;
            idSugerido = $"NOD-{_contadorNodo:D2}";
        }

        if (!DialogosRed.PedirNodo(this, idSugerido, out string id, out string nombre, out TipoNodo tipo))
            return;

        try
        {
            _ruteo.AgregarNodo(new NodoDistribucion(id, nombre, tipo, norm.X, norm.Y, "Creado en el lienzo"));
            _contadorNodo++;
            RegistrarCambioTopologia($"Vértice {id} ({tipo.Etiqueta()}) colocado en el lienzo.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "No se pudo crear el vértice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void CrearArista(string origen, string destino)
    {
        NodoDistribucion? u = _ruteo.ObtenerNodo(origen);
        NodoDistribucion? v = _ruteo.ObtenerNodo(destino);
        if (u is null || v is null)
            return;

        // Distancia sugerida: separación en el lienzo escalada a kilómetros (referencia ~600 km de ancho).
        double sugerido = Math.Max(1, Math.Round(Math.Sqrt((double)((u.PosX - v.PosX) * (u.PosX - v.PosX) + (u.PosY - v.PosY) * (u.PosY - v.PosY))) * 600.0));

        if (!DialogosRed.PedirArista(this, origen, destino, sugerido, out double km))
            return;

        try
        {
            _ruteo.AgregarArista(new AristaVial(origen, destino, km));
            RegistrarCambioTopologia($"Arista {origen} ↔ {destino} creada ({km:F1} km).");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "No se pudo crear la arista", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EliminarVertice(string id)
    {
        if (MessageBox.Show(this,
                $"¿Eliminar el vértice {id} y todas sus aristas conectadas?",
                "Eliminar vértice",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            ResultadoEliminacionNodo r = _edicion.EliminarNodoSeguro(id);
            LimpiarSeleccion();
            RegistrarCambioTopologia($"Vértice {id} eliminado ({r.AristasEliminadas} arista(s) retiradas).");
        }
        catch (NodoConPaquetesException ex) when (ex.RequiereReemplazo)
        {
            NodoDistribucion[] candidatos = CandidatosDeReemplazo(id);
            if (candidatos.Length == 0)
            {
                MessageBox.Show(this, "No hay un nodo de reemplazo disponible.", "Eliminar vértice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!DialogosRed.PedirReemplazo(this, id, ex.PaquetesConDestino, candidatos, out string reemplazo))
                return;

            try
            {
                ResultadoEliminacionNodo r = _edicion.EliminarNodoSeguro(id, reemplazo);
                LimpiarSeleccion();
                RegistrarCambioTopologia(
                    $"Vértice {id} eliminado. {r.PaquetesReasignados} destino(s) reasignados a {reemplazo}.");
            }
            catch (Exception ex2)
            {
                MessageBox.Show(this, ex2.Message, "No se pudo eliminar el vértice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "No se puede eliminar el vértice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EliminarArista(string origen, string destino)
    {
        if (MessageBox.Show(this,
                $"¿Eliminar la arista {origen} ↔ {destino}?",
                "Eliminar arista",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _ruteo.EliminarArista(origen, destino, bidireccional: true);
            LimpiarSeleccion();
            RegistrarCambioTopologia($"Arista {origen} ↔ {destino} eliminada.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "No se pudo eliminar la arista", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private NodoDistribucion[] CandidatosDeReemplazo(string idExcluido)
    {
        NodoDistribucion[] todos = _ruteo.Grafo.ObtenerNodos();
        int cantidad = 0;
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i].Id != idExcluido && todos[i].Tipo != TipoNodo.Almacen)
                cantidad++;
        }

        var resultado = new NodoDistribucion[cantidad];
        int pos = 0;
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i].Id != idExcluido && todos[i].Tipo != TipoNodo.Almacen)
                resultado[pos++] = todos[i];
        }
        return resultado;
    }

    private void RegistrarCambioTopologia(string mensaje)
    {
        _lienzo.Ruta = null;
        _lblResumen.ForeColor = TemaVisual.TextoSecundario;
        _lblResumen.Text = "La topología cambió: recalcule la ruta óptima para verla resaltada.";
        _lblEstadoLienzo.Text = mensaje;
        RefrescarDatos();
        _notificarCambioGlobal();
    }

    // ================= Cálculo de ruta =================

    /// <summary>
    /// Verifica la combinación origen/destino seleccionada y bloquea el cálculo si no es válida.
    /// Devuelve verdadero si la ruta puede calcularse.
    /// </summary>
    private bool ValidarSeleccionActual()
    {
        _btnEntregar.Enabled = false;
        if (_cmbOrigen.SelectedItem is not NodoDistribucion origen || _cmbDestino.SelectedItem is not NodoDistribucion destino)
        {
            _btnCalcular.Enabled = false;
            return false;
        }

        try
        {
            _despachoRuta.ValidarSeleccionRuta(origen.Id, destino.Id);
            _btnCalcular.Enabled = true;
            _lblResumen.ForeColor = TemaVisual.Esmeralda;
            _lblResumen.Text = $"Selección válida: {origen.Id} tiene paquetes con destino a {destino.Id}.";
            return true;
        }
        catch (LogisticaException ex)
        {
            _btnCalcular.Enabled = false;
            _lblResumen.ForeColor = TemaVisual.Carmesi;
            _lblResumen.Text = ex.Message;
            _gridEntregas.Rows.Clear();
            return false;
        }
    }

    /// <summary>
    /// Habilita la entrega solo si hay ruta calculada, un camión del almacén de origen seleccionado y
    /// al menos un paquete a bordo cuya parada está en esa ruta.
    /// </summary>
    private void ActualizarBotonEntregar()
    {
        _btnEntregar.Enabled = false;
        if (_cmbOrigen.SelectedItem is not NodoDistribucion origen
            || _cmbDestino.SelectedItem is not NodoDistribucion destino
            || _cmbVehiculoEntrega.SelectedItem is not Vehiculo camion)
            return;
        if (_lienzo.Ruta is not { ExisteRuta: true })
            return;

        _btnEntregar.Enabled = _despachoRuta.PuedeEntregarEnRuta(camion.Id, origen.Id, destino.Id);
    }

    /// <summary>
    /// Llena el selector de camiones con las unidades del almacén de origen elegido.
    /// </summary>
    private void RellenarVehiculosEntrega()
    {
        string? previo = (_cmbVehiculoEntrega.SelectedItem as Vehiculo)?.Id;
        _cmbVehiculoEntrega.Items.Clear();
        if (_cmbOrigen.SelectedItem is NodoDistribucion origen)
        {
            foreach (Vehiculo v in _almacen.ObtenerFlotaPorAlmacen(origen.Id))
                _cmbVehiculoEntrega.Items.Add(v);
        }
        if (_cmbVehiculoEntrega.Items.Count == 0)
            return;

        int indice = 0;
        for (int i = 0; i < _cmbVehiculoEntrega.Items.Count; i++)
        {
            if (_cmbVehiculoEntrega.Items[i] is Vehiculo v && v.Id == previo)
            {
                indice = i;
                break;
            }
        }
        _cmbVehiculoEntrega.SelectedIndex = indice;
    }

    /// <summary>
    /// Entrega los paquetes del camión cuyas paradas están en la ruta calculada; el resto queda a bordo.
    /// </summary>
    private void EntregarPaquetes()
    {
        try
        {
            if (_cmbOrigen.SelectedItem is not NodoDistribucion origen
                || _cmbDestino.SelectedItem is not NodoDistribucion destino
                || _cmbVehiculoEntrega.SelectedItem is not Vehiculo camion)
                throw new InvalidOperationException("Seleccione almacén, destino y camión.");

            Pedido[] entregados = _despachoRuta.EntregarEnRuta(camion.Id, origen.Id, destino.Id);
            _notificarCambioGlobal();
            CalcularRuta();
            MessageBox.Show(
                this,
                $"{entregados.Length} paquete(s) entregados por {camion.Id}. Quedan a bordo: {camion.CantidadPedidos}.",
                "Entrega completada",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "No se pudo entregar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void CalcularRuta()
    {
        if (_cmbOrigen.SelectedItem is not NodoDistribucion origen || _cmbDestino.SelectedItem is not NodoDistribucion destino)
            return;

        if (!ValidarSeleccionActual())
        {
            MessageBox.Show(this, _lblResumen.Text, "Ruta no permitida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            RutaEntrega ruta = _ruteo.CalcularRutaOptima(origen.Id, destino.Id);
            _lienzo.Ruta = ruta;

            _lblResumen.ForeColor = ruta.ExisteRuta ? TemaVisual.Esmeralda : TemaVisual.Carmesi;
            _lblResumen.Text = ruta.Mensaje;
            _txtHojaRuta.Text = _despachoRuta.DescribirPaquetesRuta(origen.Id, destino.Id)
                + Environment.NewLine + ruta.HojaDeRutaTexto;
            _txtHojaRuta.SelectionStart = 0;

            _gridTraza.Rows.Clear();
            for (int i = 0; i < ruta.PasosDijkstra.Length; i++)
            {
                PasoDijkstra paso = ruta.PasosDijkstra[i];
                _gridTraza.Rows.Add(
                    paso.Iteracion,
                    $"{paso.NodoActualId} ({paso.NodoActualNombre})",
                    paso.DistanciaAcumulada.ToString("F1"),
                    paso.NodosVisitadosResumen,
                    paso.DistanciasResumen);
            }

            MostrarEntregasPorParada(ruta, origen.Id);
            ActualizarBotonEntregar();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Error en el cálculo de ruta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void MostrarEntregasPorParada(RutaEntrega ruta, string almacenId)
    {
        _gridEntregas.Rows.Clear();
        Pedido[] paquetes = _despachoRuta.ObtenerPaquetesConsolidables(almacenId, ruta);
        EntregaParada[] entregas = _despachoRuta.ObtenerEntregasPorParada(ruta, paquetes);
        NodoDistribucion[] nodos = ruta.SecuenciaNodos;

        for (int i = 0; i < nodos.Length; i++)
        {
            if (i == 0)
            {
                _gridEntregas.Rows.Add(
                    $"0 · origen", nodos[0].Id, nodos[0].Tipo.Etiqueta(), "—", "Carga inicial", "—", "—",
                    $"{paquetes.Length} paquete(s) subidos en {almacenId}");
                continue;
            }

            int entregasParada = 0;
            for (int k = 0; k < entregas.Length; k++)
            {
                EntregaParada e = entregas[k];
                if (e.IndiceParada != i)
                    continue;
                entregasParada++;
                _gridEntregas.Rows.Add(
                    i,
                    e.Nodo.Id,
                    e.Nodo.Tipo.Etiqueta(),
                    e.Pedido.Paquete.NumeroGuia,
                    e.Pedido.Id,
                    e.Pedido.Paquete.Servicio.ToString(),
                    e.Pedido.Paquete.PesoKg.ToString("F2"),
                    e.Pedido.Paquete.PrioridadCompuesta);
            }

            if (entregasParada == 0)
                _gridEntregas.Rows.Add(i, nodos[i].Id, nodos[i].Tipo.Etiqueta(), "—", "Solo tránsito", "—", "—", "—");
        }
    }

    /// <summary>
    /// Refresca selectores de origen/destino, la matriz de adyacencia y el lienzo.
    /// </summary>
    public void RefrescarDatos()
    {
        NodoDistribucion[] nodos = _ruteo.Grafo.ObtenerNodos();
        string? origenPrevio = (_cmbOrigen.SelectedItem as NodoDistribucion)?.Id;
        string? destinoPrevio = (_cmbDestino.SelectedItem as NodoDistribucion)?.Id;

        _cmbOrigen.Items.Clear();
        _cmbDestino.Items.Clear();
        foreach (NodoDistribucion n in nodos)
        {
            _cmbOrigen.Items.Add(n);
            _cmbDestino.Items.Add(n);
        }

        if (_cmbOrigen.Items.Count > 0)
            _cmbOrigen.SelectedIndex = IndiceDe(_cmbOrigen, origenPrevio ?? "ALM-CDMX");
        if (_cmbDestino.Items.Count > 0)
            _cmbDestino.SelectedIndex = IndiceDe(_cmbDestino, destinoPrevio ?? "PR-01");

        ActualizarTablasEntregas();
        ActualizarMatrizAdyacencia();
        _lienzo.Invalidate();
        ValidarSeleccionActual();
    }

    /// <summary>
    /// Actualiza las tablas de carros con carga y de pedidos entregados (lo llama el menú al abrir el módulo).
    /// </summary>
    public void RefrescarEntregas() => ActualizarTablasEntregas();

    /// <summary>
    /// Llena las tablas de carros con carga y de pedidos entregados.
    /// </summary>
    private void ActualizarTablasEntregas()
    {
        _gridCarros.Rows.Clear();
        Vehiculo[] flota = _almacen.ObtenerVehiculosConCarga();
        _tabCarros.Text = $"Carros con carga para entregar ({flota.Length})";
        for (int i = 0; i < flota.Length; i++)
        {
            Vehiculo v = flota[i];
            Pedido[] aBordo = v.ObtenerPedidosAsignados();
            var guias = new string[aBordo.Length];
            for (int j = 0; j < aBordo.Length; j++)
                guias[j] = aBordo[j].Paquete.NumeroGuia;

            _gridCarros.Rows.Add(
                v.Id,
                v.AlmacenId,
                v.Modelo,
                $"{v.CargaActualKg:F2} / {v.CapacidadMaximaKg:F1}",
                $"{v.VolumenActualM3:F2} / {v.CapacidadMaximaM3:F1}",
                aBordo.Length,
                string.Join(", ", guias));
        }

        _gridEntregados.Rows.Clear();
        Pedido[] entregados = _almacen.ObtenerPedidosEntregados();
        for (int i = 0; i < entregados.Length; i++)
        {
            Pedido p = entregados[i];
            _gridEntregados.Rows.Add(
                p.Paquete.NumeroGuia,
                p.Id,
                p.NodoOrigenId,
                p.NodoDestinoId,
                p.VehiculoAsignadoId ?? "—",
                p.Estado.ToString());
        }
    }

    private void ActualizarMatrizAdyacencia()
    {
        double[,] matriz = _ruteo.Grafo.ObtenerMatrizAdyacencia(out string[] encabezados);
        _gridMatriz.Columns.Clear();
        _gridMatriz.Rows.Clear();

        _gridMatriz.Columns.Add("Nodo", "De \\ a");
        _gridMatriz.Columns[0].Width = 110;
        for (int i = 0; i < encabezados.Length; i++)
        {
            _gridMatriz.Columns.Add($"C{i}", encabezados[i]);
            _gridMatriz.Columns[i + 1].Width = 96;
        }

        for (int i = 0; i < encabezados.Length; i++)
        {
            var fila = new object[encabezados.Length + 1];
            fila[0] = encabezados[i];
            for (int j = 0; j < encabezados.Length; j++)
                fila[j + 1] = double.IsPositiveInfinity(matriz[i, j]) ? "∞" : matriz[i, j].ToString("F0");
            _gridMatriz.Rows.Add(fila);
        }
    }

    private static int IndiceDe(ComboBox cmb, string id)
    {
        for (int i = 0; i < cmb.Items.Count; i++)
        {
            if (cmb.Items[i] is NodoDistribucion n && n.Id == id)
                return i;
        }
        return 0;
    }
}
