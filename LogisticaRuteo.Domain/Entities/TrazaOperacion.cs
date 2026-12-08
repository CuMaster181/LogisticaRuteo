using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Registro inmutable de una operación logística apilada para auditoría y reversión (Rollback / Undo).
/// </summary>
public sealed class TrazaOperacion
{
    /// <summary>
    /// Identificador único de la traza.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Marca de tiempo de ejecución.
    /// </summary>
    public DateTime Timestamp { get; }

    /// <summary>
    /// Tipo de operación transaccional realizada.
    /// </summary>
    public TipoOperacionTraza TipoOperacion { get; }

    /// <summary>
    /// Identificador del pedido afectado.
    /// </summary>
    public string PedidoId { get; }

    /// <summary>
    /// Número de guía asociado al pedido.
    /// </summary>
    public string NumeroGuia { get; }

    /// <summary>
    /// Estado del pedido antes de la operación.
    /// </summary>
    public EstadoPedido EstadoAnterior { get; }

    /// <summary>
    /// Estado del pedido después de la operación.
    /// </summary>
    public EstadoPedido EstadoNuevo { get; }

    /// <summary>
    /// Vehículo involucrado antes de la operación (si aplica).
    /// </summary>
    public string? VehiculoAnteriorId { get; }

    /// <summary>
    /// Vehículo involucrado después de la operación (si aplica).
    /// </summary>
    public string? VehiculoNuevoId { get; }

    /// <summary>
    /// Descripción legible para la bitácora de auditoría.
    /// </summary>
    public string Descripcion { get; }

    /// <summary>
    /// Inicializa un registro de traza transaccional.
    /// </summary>
    public TrazaOperacion(
        string id,
        TipoOperacionTraza tipoOperacion,
        string pedidoId,
        string numeroGuia,
        EstadoPedido estadoAnterior,
        EstadoPedido estadoNuevo,
        string? vehiculoAnteriorId,
        string? vehiculoNuevoId,
        string descripcion)
    {
        Id = id;
        Timestamp = DateTime.Now;
        TipoOperacion = tipoOperacion;
        PedidoId = pedidoId;
        NumeroGuia = numeroGuia;
        EstadoAnterior = estadoAnterior;
        EstadoNuevo = estadoNuevo;
        VehiculoAnteriorId = vehiculoAnteriorId;
        VehiculoNuevoId = vehiculoNuevoId;
        Descripcion = descripcion;
    }

    /// <summary>
    /// Representación textual para la pila de auditoría.
    /// </summary>
    public override string ToString() =>
        $"[{Timestamp:HH:mm:ss}] {TipoOperacion} | Pedido {PedidoId} ({EstadoAnterior} -> {EstadoNuevo})";
}
