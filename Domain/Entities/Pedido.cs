using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Representa un pedido logístico que vincula un cliente, un paquete y su estado de despacho.
/// </summary>
public sealed class Pedido
{
    /// <summary>
    /// Identificador único del pedido.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Identificador del cliente solicitante.
    /// </summary>
    public string ClienteId { get; }

    /// <summary>
    /// Nombre del cliente para visualización directa.
    /// </summary>
    public string NombreCliente { get; }

    /// <summary>
    /// Paquete asociado al pedido.
    /// </summary>
    public Paquete Paquete { get; }

    /// <summary>
    /// Estado actual dentro del flujo operativo.
    /// </summary>
    public EstadoPedido Estado { get; set; }

    /// <summary>
    /// Almacén de origen donde reside el paquete asociado.
    /// </summary>
    public string NodoOrigenId
    {
        get => Paquete.AlmacenOrigenId;
        set => Paquete.AlmacenOrigenId = string.IsNullOrWhiteSpace(value)
            ? Paquete.AlmacenOrigenId
            : value.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Nodo destino del envío.
    /// </summary>
    public string NodoDestinoId
    {
        get => Paquete.NodoDestinoId;
        set => Paquete.NodoDestinoId = value?.Trim().ToUpperInvariant() ?? string.Empty;
    }

    /// <summary>
    /// Identificador del vehículo asignado, si existe.
    /// </summary>
    public string? VehiculoAsignadoId { get; set; }

    /// <summary>
    /// Fecha y hora de creación del pedido.
    /// </summary>
    public DateTime FechaCreacion { get; }

    /// <summary>
    /// Inicializa un nuevo pedido en estado inicial <see cref="EstadoPedido.EnRecepcion"/>.
    /// </summary>
    public Pedido(
        string id,
        string clienteId,
        string nombreCliente,
        Paquete paquete,
        string nodoOrigenId = "",
        string nodoDestinoId = "")
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("El ID del pedido es obligatorio.", nameof(id));
        if (string.IsNullOrWhiteSpace(clienteId))
            throw new ArgumentException("El ID del cliente es obligatorio.", nameof(clienteId));

        Id = id.Trim();
        ClienteId = clienteId.Trim();
        NombreCliente = string.IsNullOrWhiteSpace(nombreCliente) ? clienteId : nombreCliente.Trim();
        Paquete = paquete ?? throw new ArgumentNullException(nameof(paquete));
        if (!string.IsNullOrWhiteSpace(nodoOrigenId))
            Paquete.AlmacenOrigenId = nodoOrigenId.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(nodoDestinoId))
            Paquete.NodoDestinoId = nodoDestinoId.Trim().ToUpperInvariant();
        Estado = EstadoPedido.EnRecepcion;
        FechaCreacion = DateTime.Now;
    }

    /// <summary>
    /// Indica si el pedido aún espera en el buffer de recepción o en la cola de prioridad (sin salir del almacén).
    /// </summary>
    public bool EstaPendiente => Estado is EstadoPedido.EnRecepcion or EstadoPedido.EnColaDespacho;

    /// <summary>
    /// Indica si el pedido sigue activo en la red (no entregado ni cancelado).
    /// </summary>
    public bool EstaActivo => Estado is not (EstadoPedido.Entregado or EstadoPedido.Cancelado);

    /// <summary>
    /// Representación legible del pedido.
    /// </summary>
    public override string ToString() =>
        $"{Id} | {Paquete.NumeroGuia} | {Paquete.Servicio} | {NodoOrigenId}->{NodoDestinoId} | {Estado}";
}
