using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Vértice de la red logística de 4 niveles (Almacén, Centro de Clasificación, Centro de Distribución o Punto de Recogida).
/// </summary>
public sealed class NodoDistribucion
{
    /// <summary>
    /// Identificador único del nodo en el grafo.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Nombre descriptivo de la instalación o punto de entrega.
    /// </summary>
    public string Nombre { get; set; }

    /// <summary>
    /// Clasificación funcional de nivel dentro de la jerarquía de 4 niveles.
    /// </summary>
    public TipoNodo Tipo { get; set; }

    /// <summary>
    /// Coordenada horizontal normalizada (0.0 a 1.0) para renderizado GDI+.
    /// </summary>
    public float PosX { get; set; }

    /// <summary>
    /// Coordenada vertical normalizada (0.0 a 1.0) para renderizado GDI+.
    /// </summary>
    public float PosY { get; set; }

    /// <summary>
    /// Dirección o zona geográfica del nodo.
    /// </summary>
    public string Direccion { get; set; }

    /// <summary>
    /// Inicializa un nuevo nodo de distribución.
    /// </summary>
    public NodoDistribucion(string id, string nombre, TipoNodo tipo, float posX, float posY, string direccion = "")
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("El ID del nodo es obligatorio.", nameof(id));
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre del nodo es obligatorio.", nameof(nombre));

        Id = id.Trim().ToUpperInvariant();
        Nombre = nombre.Trim();
        Tipo = tipo;
        PosX = Math.Clamp(posX, 0.04f, 0.96f);
        PosY = Math.Clamp(posY, 0.05f, 0.92f);
        Direccion = direccion?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Etiqueta corta para selectores y renderizado.
    /// </summary>
    public override string ToString() => $"{Id} - {Nombre} [{Tipo}]";
}
