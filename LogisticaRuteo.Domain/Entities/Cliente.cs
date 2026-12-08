namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Representa a un cliente remitente o destinatario dentro del sistema logístico.
/// </summary>
public sealed class Cliente
{
    /// <summary>
    /// Identificador único del cliente.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Nombre completo o razón social del cliente.
    /// </summary>
    public string Nombre { get; set; }

    /// <summary>
    /// Teléfono de contacto.
    /// </summary>
    public string Telefono { get; set; }

    /// <summary>
    /// Correo electrónico de notificación.
    /// </summary>
    public string Email { get; set; }

    /// <summary>
    /// Dirección física registrada.
    /// </summary>
    public string Direccion { get; set; }

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="Cliente"/> validando campos obligatorios.
    /// </summary>
    public Cliente(string id, string nombre, string telefono, string email, string direccion)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("El ID del cliente es obligatorio.", nameof(id));
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre del cliente es obligatorio.", nameof(nombre));

        Id = id.Trim();
        Nombre = nombre.Trim();
        Telefono = telefono?.Trim() ?? string.Empty;
        Email = email?.Trim() ?? string.Empty;
        Direccion = direccion?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Representación textual del cliente para visualización en listas.
    /// </summary>
    public override string ToString() => $"{Id} - {Nombre}";
}
