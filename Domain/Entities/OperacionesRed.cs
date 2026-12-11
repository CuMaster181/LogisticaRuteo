namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Resumen de una eliminación segura de nodo de la red logística: aristas retiradas y paquetes reasignados.
/// </summary>
public sealed class ResultadoEliminacionNodo
{
    /// <summary>
    /// Identificador del nodo eliminado.
    /// </summary>
    public string NodoId { get; init; } = string.Empty;

    /// <summary>
    /// Cantidad de aristas incidentes que se eliminaron en cascada.
    /// </summary>
    public int AristasEliminadas { get; init; }

    /// <summary>
    /// Cantidad de pedidos activos cuyo destino fue reasignado al nodo de reemplazo.
    /// </summary>
    public int PaquetesReasignados { get; init; }

    /// <summary>
    /// Nodo que recibió los destinos reasignados, si aplicó.
    /// </summary>
    public string? NodoReemplazoId { get; init; }
}

/// <summary>
/// Resultado de una reversión: la operación deshecha y las entregas que se omitieron por ser definitivas.
/// </summary>
public sealed class ResultadoReversion
{
    /// <summary>
    /// Traza de la operación que se revirtió.
    /// </summary>
    public TrazaOperacion Revertida { get; init; } = null!;

    /// <summary>
    /// Avisos de las entregas que no se pueden revertir y se conservaron como registro definitivo.
    /// </summary>
    public string[] Advertencias { get; init; } = Array.Empty<string>();
}
