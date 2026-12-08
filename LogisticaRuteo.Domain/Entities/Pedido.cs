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
    /// Nodo origen del envío (generalmente un almacén central).
    /// </summary>
    public string NodoOrigenId { get; set; }

    /// <summary>
    /// Nodo destino del envío.
    /// </summary>
    public string NodoDestinoId { get; set; }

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
        string nodoOrigenId,
        string nodoDestinoId)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("El ID del pedido es obligatorio.", nameof(id));
        if (string.IsNullOrWhiteSpace(clienteId))
            throw new ArgumentException("El ID del cliente es obligatorio.", nameof(clienteId));

        Id = id.Trim();
        ClienteId = clienteId.Trim();
        NombreCliente = string.IsNullOrWhiteSpace(nombreCliente) ? clienteId : nombreCliente.Trim();
        Paquete = paquete ?? throw new ArgumentNullException(nameof(paquete));
        NodoOrigenId = nodoOrigenId?.Trim() ?? string.Empty;
        NodoDestinoId = string.IsNullOrWhiteSpace(nodoDestinoId) ? paquete.NodoDestinoId : nodoDestinoId.Trim();
        Estado = EstadoPedido.EnRecepcion;
        FechaCreacion = DateTime.Now;
    }

    /// <summary>
    /// Representación legible del pedido.
    /// </summary>
    public override string ToString() =>
        $"{Id} | Guía {Paquete.NumeroGuia} | {Paquete.Servicio} | {Estado}";
}
