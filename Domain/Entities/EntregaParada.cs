namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Entrega programada de un paquete en una parada concreta del recorrido de un camión.
/// </summary>
public sealed class EntregaParada
{
    /// <summary>
    /// Índice de la parada dentro de la ruta (0 = origen).
    /// </summary>
    public int IndiceParada { get; init; }

    /// <summary>
    /// Vértice donde se descarga el paquete.
    /// </summary>
    public NodoDistribucion Nodo { get; init; } = null!;

    /// <summary>
    /// Pedido que se descarga en esta parada.
    /// </summary>
    public Pedido Pedido { get; init; } = null!;
}
