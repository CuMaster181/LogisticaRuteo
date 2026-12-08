namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Arista ponderada que modela un tramo vial entre dos nodos de la red logística.
/// </summary>
public sealed class AristaVial
{
    /// <summary>
    /// Identificador único del nodo de origen.
    /// </summary>
    public string OrigenId { get; }

    /// <summary>
    /// Identificador único del nodo de destino.
    /// </summary>
    public string DestinoId { get; }

    /// <summary>
    /// Distancia física en kilómetros (peso principal para Dijkstra).
    /// </summary>
    public double DistanciaKm { get; }

    /// <summary>
    /// Tiempo estimado de recorrido en minutos.
    /// </summary>
    public double TiempoEstimadoMin { get; }

    /// <summary>
    /// Costo operativo estimado del tramo en pesos mexicanos (MXN).
    /// </summary>
    public double CostoOperativo { get; }

    /// <summary>
    /// Indica si la arista se registró como tramo bidireccional.
    /// </summary>
    public bool Bidireccional { get; }

    /// <summary>
    /// Inicializa una arista vial ponderada validando pesos no negativos.
    /// </summary>
    public AristaVial(
        string origenId,
        string destinoId,
        double distanciaKm,
        double tiempoEstimadoMin = 0,
        double costoOperativo = 0,
        bool bidireccional = true)
    {
        if (string.IsNullOrWhiteSpace(origenId))
            throw new ArgumentException("El nodo origen es obligatorio.", nameof(origenId));
        if (string.IsNullOrWhiteSpace(destinoId))
            throw new ArgumentException("El nodo destino es obligatorio.", nameof(destinoId));
        if (distanciaKm <= 0)
            throw new ArgumentOutOfRangeException(nameof(distanciaKm), "La distancia de la arista debe ser positiva.");

        OrigenId = origenId.Trim().ToUpperInvariant();
        DestinoId = destinoId.Trim().ToUpperInvariant();
        DistanciaKm = Math.Round(distanciaKm, 2);
        TiempoEstimadoMin = tiempoEstimadoMin > 0 ? Math.Round(tiempoEstimadoMin, 1) : Math.Round(distanciaKm * 1.4, 1);
        CostoOperativo = costoOperativo > 0 ? Math.Round(costoOperativo, 2) : Math.Round(distanciaKm * 14.5, 2);
        Bidireccional = bidireccional;
    }

    /// <summary>
    /// Descripción del tramo vial.
    /// </summary>
    public override string ToString() => $"{OrigenId} -> {DestinoId} ({DistanciaKm:F1} km)";
}
