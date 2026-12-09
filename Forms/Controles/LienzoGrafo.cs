using System.Drawing;
using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.Windows.Forms;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Forms.Tema;
using LogisticaRuteo.Services.Servicios;

namespace LogisticaRuteo.Forms.Controles;

/// <summary>
/// Modo activo del lienzo interactivo de la red logística.
/// </summary>
public enum ModoEdicionRed
{
    /// <summary>Seleccionar y arrastrar vértices para reposicionarlos.</summary>
    Seleccionar = 0,

    /// <summary>Clic en un punto libre para colocar un nuevo vértice en esas coordenadas.</summary>
    ColocarVertice = 1,

    /// <summary>Dos clics (origen y destino) para crear una arista ponderada.</summary>
    CrearArista = 2,

    /// <summary>Clic sobre un vértice o arista para eliminarlo.</summary>
    EliminarElemento = 3
}

/// <summary>
/// Lienzo GDI+ con doble búfer. Dibuja la topología de 4 niveles con forma y color por tipo,
/// pesos sobre las aristas y la ruta óptima resaltada. Gestiona clics, arrastre y detección de aciertos.
/// </summary>
public sealed class LienzoGrafo : Panel
{
    private const int MargenX = 56;
    private const int MargenY = 44;
    private const int AlturaLeyenda = 54;
    private const float RadioHitNodo = 16f;
    private const float DistanciaHitArista = 6f;

    private readonly ServicioRuteoLogistico _ruteo;
    private ModoEdicionRed _modo = ModoEdicionRed.Seleccionar;
    private RutaEntrega? _ruta;
    private string? _nodoSeleccionado;
    private (string Origen, string Destino)? _aristaSeleccionada;
    private string? _arrastrando;
    private Point _inicioArrastre;
    private bool _seArrastro;

    /// <summary>
    /// Crea el lienzo sobre la red compartida.
    /// </summary>
    public LienzoGrafo(ServicioRuteoLogistico ruteo)
    {
        _ruteo = ruteo;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(241, 245, 249);
        Resize += (_, _) => Invalidate();
    }

    /// <summary>
    /// Modo de edición activo; cambia el cursor según la acción.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ModoEdicionRed Modo
    {
        get => _modo;
        set
        {
            _modo = value;
            Cursor = value == ModoEdicionRed.ColocarVertice ? Cursors.Cross : Cursors.Default;
            Invalidate();
        }
    }

    /// <summary>
    /// Vértice resaltado (selección o origen pendiente de una arista).
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? NodoSeleccionado
    {
        get => _nodoSeleccionado;
        set { _nodoSeleccionado = value; Invalidate(); }
    }

    /// <summary>
    /// Arista resaltada por selección.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public (string Origen, string Destino)? AristaSeleccionada
    {
        get => _aristaSeleccionada;
        set { _aristaSeleccionada = value; Invalidate(); }
    }

    /// <summary>
    /// Ruta óptima calculada que se resalta sobre la red; <c>null</c> limpia el resaltado.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RutaEntrega? Ruta
    {
        get => _ruta;
        set { _ruta = value; Invalidate(); }
    }

    /// <summary>
    /// Se dispara al hacer clic en un punto libre; entrega la posición normalizada (0–1).
    /// </summary>
    public event Action<PointF>? ClicEnVacio;

    /// <summary>
    /// Se dispara al hacer clic sobre un vértice.
    /// </summary>
    public event Action<string>? ClicEnNodo;

    /// <summary>
    /// Se dispara al hacer clic sobre una arista (origen y destino).
    /// </summary>
    public event Action<string, string>? ClicEnArista;

    /// <summary>
    /// Se dispara al terminar de arrastrar un vértice a una nueva posición.
    /// </summary>
    public event Action<string>? NodoMovido;

    private RectangleF AreaUtil() => new(
        MargenX,
        MargenY,
        Math.Max(160, Width - (2 * MargenX)),
        Math.Max(160, Height - (2 * MargenY) - AlturaLeyenda));

    private PointF Mapear(NodoDistribucion n)
    {
        RectangleF a = AreaUtil();
        return new PointF(a.X + (n.PosX * a.Width), a.Y + (n.PosY * a.Height));
    }

    private PointF Normalizar(PointF p)
    {
        RectangleF a = AreaUtil();
        return new PointF(
            Math.Clamp((p.X - a.X) / a.Width, 0.04f, 0.96f),
            Math.Clamp((p.Y - a.Y) / a.Height, 0.05f, 0.92f));
    }

    private static PointF P(Point p) => new(p.X, p.Y);

    private string? NodoEn(Point punto)
    {
        PointF p = P(punto);
        NodoDistribucion[] nodos = _ruteo.Grafo.ObtenerNodos();
        for (int i = 0; i < nodos.Length; i++)
        {
            PointF c = Mapear(nodos[i]);
            if (Distancia(p, c) <= RadioHitNodo)
                return nodos[i].Id;
        }
        return null;
    }

    private (string Origen, string Destino)? ArcoEn(Point punto)
    {
        PointF p = P(punto);
        AristaVial[] aristas = _ruteo.Grafo.ObtenerTodasLasAristas();
        for (int i = 0; i < aristas.Length; i++)
        {
            NodoDistribucion? u = _ruteo.Grafo.ObtenerNodo(aristas[i].OrigenId);
            NodoDistribucion? v = _ruteo.Grafo.ObtenerNodo(aristas[i].DestinoId);
            if (u is null || v is null)
                continue;
            if (DistanciaPuntoSegmento(p, Mapear(u), Mapear(v)) <= DistanciaHitArista)
                return (aristas[i].OrigenId, aristas[i].DestinoId);
        }
        return null;
    }

    private static float Distancia(PointF a, PointF b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return MathF.Sqrt((dx * dx) + (dy * dy));
    }

    private static float DistanciaPuntoSegmento(PointF p, PointF a, PointF b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        float len2 = (dx * dx) + (dy * dy);
        if (len2 < 1e-3f)
            return Distancia(p, a);
        float t = Math.Clamp((((p.X - a.X) * dx) + ((p.Y - a.Y) * dy)) / len2, 0f, 1f);
        return Distancia(p, new PointF(a.X + (t * dx), a.Y + (t * dy)));
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;

        string? nodo = NodoEn(e.Location);
        if (nodo is not null)
        {
            if (Modo == ModoEdicionRed.Seleccionar)
            {
                _arrastrando = nodo;
                _inicioArrastre = e.Location;
                _seArrastro = false;
            }
            else
            {
                ClicEnNodo?.Invoke(nodo);
            }
            return;
        }

        if (ArcoEn(e.Location) is { } arco)
        {
            ClicEnArista?.Invoke(arco.Origen, arco.Destino);
            return;
        }

        ClicEnVacio?.Invoke(Normalizar(P(e.Location)));
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_arrastrando is null || e.Button != MouseButtons.Left)
            return;

        int desplazamiento = Math.Abs(e.X - _inicioArrastre.X) + Math.Abs(e.Y - _inicioArrastre.Y);
        if (!_seArrastro && desplazamiento < 4)
            return;

        _seArrastro = true;
        PointF nueva = Normalizar(P(e.Location));
        _ruteo.MoverNodo(_arrastrando, nueva.X, nueva.Y);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_arrastrando is null)
            return;

        string id = _arrastrando;
        bool movido = _seArrastro;
        _arrastrando = null;

        if (movido)
            NodoMovido?.Invoke(id);
        else
            ClicEnNodo?.Invoke(id);

        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        NodoDistribucion[] nodos = _ruteo.Grafo.ObtenerNodos();
        AristaVial[] aristas = _ruteo.Grafo.ObtenerTodasLasAristas();

        using var penArista = new Pen(Color.FromArgb(148, 163, 184), 2F);
        using var penSeleccion = new Pen(TemaVisual.AmbarPrioridad, 4.5F);
        using var fuentePeso = new Font("Segoe UI", 8F, FontStyle.Bold);
        using var brochaPeso = new SolidBrush(Color.FromArgb(51, 65, 85));
        using var brochaFondoPeso = new SolidBrush(Color.FromArgb(235, 255, 255, 255));

        // 1. Aristas con su peso (bidireccionales se dibujan una sola vez)
        for (int i = 0; i < aristas.Length; i++)
        {
            AristaVial a = aristas[i];
            if (a.Bidireccional && string.CompareOrdinal(a.OrigenId, a.DestinoId) > 0)
                continue;

            NodoDistribucion? u = _ruteo.Grafo.ObtenerNodo(a.OrigenId);
            NodoDistribucion? v = _ruteo.Grafo.ObtenerNodo(a.DestinoId);
            if (u is null || v is null)
                continue;

            PointF p1 = Mapear(u);
            PointF p2 = Mapear(v);
            bool seleccionada = _aristaSeleccionada is { } s
                && ((s.Origen == a.OrigenId && s.Destino == a.DestinoId) || (s.Origen == a.DestinoId && s.Destino == a.OrigenId));

            g.DrawLine(seleccionada ? penSeleccion : penArista, p1, p2);

            var medio = new PointF((p1.X + p2.X) / 2F, (p1.Y + p2.Y) / 2F);
            string etiqueta = $"{a.DistanciaKm:F0} km";
            SizeF sz = g.MeasureString(etiqueta, fuentePeso);
            g.FillRectangle(brochaFondoPeso, medio.X - (sz.Width / 2F) - 2, medio.Y - (sz.Height / 2F) - 1, sz.Width + 4, sz.Height + 2);
            g.DrawString(etiqueta, fuentePeso, brochaPeso, medio.X - (sz.Width / 2F), medio.Y - (sz.Height / 2F));
        }

        // 2. Ruta óptima resaltada
        if (_ruta is { ExisteRuta: true } ruta)
        {
            using var penHalo = new Pen(Color.FromArgb(90, 6, 182, 212), 11F) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var penRuta = new Pen(TemaVisual.CianPrimario, 4.5F) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            for (int i = 0; i < ruta.SecuenciaAristas.Length; i++)
            {
                AristaVial ar = ruta.SecuenciaAristas[i];
                NodoDistribucion? u = _ruteo.Grafo.ObtenerNodo(ar.OrigenId);
                NodoDistribucion? v = _ruteo.Grafo.ObtenerNodo(ar.DestinoId);
                if (u is null || v is null)
                    continue;
                g.DrawLine(penHalo, Mapear(u), Mapear(v));
                g.DrawLine(penRuta, Mapear(u), Mapear(v));
            }
        }

        // 3. Vértices por tipo (forma + color)
        using var fuenteNodo = new Font("Segoe UI", 8F, FontStyle.Bold);
        using var brochaHalo = new SolidBrush(Color.FromArgb(110, 245, 158, 11));
        for (int i = 0; i < nodos.Length; i++)
        {
            NodoDistribucion n = nodos[i];
            PointF c = Mapear(n);
            bool enRuta = EstaEnRuta(n.Id);
            bool aislado = _ruteo.Grafo.ObtenerAdyacentes(n.Id).Length == 0;
            bool seleccionado = string.Equals(_nodoSeleccionado, n.Id, StringComparison.OrdinalIgnoreCase);

            if (enRuta)
                g.FillEllipse(brochaHalo, c.X - 20, c.Y - 20, 40, 40);
            if (seleccionado)
                g.DrawEllipse(penSeleccion, c.X - 22, c.Y - 22, 44, 44);

            Color relleno = aislado ? TemaVisual.Carmesi : TemaVisual.ColorTipo(n.Tipo);
            using var brocha = new SolidBrush(relleno);
            using var borde = new Pen(Color.White, 2F);
            DibujarForma(g, n.Tipo, c, 1f, brocha, borde);

            SizeF szId = g.MeasureString(n.Id, fuenteNodo);
            g.DrawString(n.Id, fuenteNodo, Brushes.Black, c.X - (szId.Width / 2F), c.Y + 16);
        }

        DibujarLeyenda(g);
    }

    private bool EstaEnRuta(string nodoId)
    {
        if (_ruta is not { ExisteRuta: true })
            return false;
        for (int i = 0; i < _ruta.SecuenciaNodos.Length; i++)
        {
            if (_ruta.SecuenciaNodos[i].Id == nodoId)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Dibuja la forma de un tipo de nodo: cuadrado (Almacén), triángulo (Clasificación),
    /// rombo (Distribución) y círculo (Punto de Recogida). <paramref name="escala"/> permite usarla en la leyenda.
    /// </summary>
    private static void DibujarForma(Graphics g, TipoNodo tipo, PointF c, float escala, Brush relleno, Pen borde)
    {
        float r = 13f * escala;
        switch (tipo)
        {
            case TipoNodo.Almacen:
                g.FillRectangle(relleno, c.X - r, c.Y - r, 2 * r, 2 * r);
                g.DrawRectangle(borde, c.X - r, c.Y - r, 2 * r, 2 * r);
                break;

            case TipoNodo.CentroClasificacion:
            {
                PointF[] triangulo =
                [
                    new(c.X, c.Y - (r * 1.15f)),
                    new(c.X + r, c.Y + (r * 0.85f)),
                    new(c.X - r, c.Y + (r * 0.85f))
                ];
                g.FillPolygon(relleno, triangulo);
                g.DrawPolygon(borde, triangulo);
                break;
            }

            case TipoNodo.CentroDistribucion:
            {
                PointF[] rombo =
                [
                    new(c.X, c.Y - (r * 1.15f)),
                    new(c.X + (r * 1.15f), c.Y),
                    new(c.X, c.Y + (r * 1.15f)),
                    new(c.X - (r * 1.15f), c.Y)
                ];
                g.FillPolygon(relleno, rombo);
                g.DrawPolygon(borde, rombo);
                break;
            }

            default:
                g.FillEllipse(relleno, c.X - r, c.Y - r, 2 * r, 2 * r);
                g.DrawEllipse(borde, c.X - r, c.Y - r, 2 * r, 2 * r);
                break;
        }
    }

    private void DibujarLeyenda(Graphics g)
    {
        using var fuente = new Font("Segoe UI", 8F);
        float mitad = Width / 2F;
        float baseY = Height - AlturaLeyenda + 8;
        TipoNodo[] tipos = [TipoNodo.Almacen, TipoNodo.CentroClasificacion, TipoNodo.CentroDistribucion, TipoNodo.PuntoRecogida];

        for (int i = 0; i < tipos.Length; i++)
        {
            float x = 12 + ((i % 2) * mitad);
            float y = baseY + ((i / 2) * 20);
            using var brocha = new SolidBrush(TemaVisual.ColorTipo(tipos[i]));
            using var borde = new Pen(Color.White, 1F);
            DibujarForma(g, tipos[i], new PointF(x + 8, y + 8), 0.55f, brocha, borde);
            g.DrawString(tipos[i].Etiqueta(), fuente, Brushes.Black, x + 22, y);
        }

        // Nodo aislado (sin aristas): rojo
        float xAislado = 12 + mitad;
        float yAislado = baseY + 40;
        using var brochaAislado = new SolidBrush(TemaVisual.Carmesi);
        g.FillEllipse(brochaAislado, xAislado, yAislado, 14, 14);
        g.DrawString("Nodo aislado / no conexo", fuente, Brushes.Black, xAislado + 22, yAislado - 2);
    }
}
