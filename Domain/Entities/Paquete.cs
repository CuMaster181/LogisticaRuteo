using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Entidad que describe un paquete físico ubicado en un almacén de origen específico,
/// sujeto a recepción, indexación, ordenamiento y despacho consolidado.
/// </summary>
public sealed class Paquete
{
    /// <summary>
    /// Número de guía único del envío (clave de indexación en ABB y Tabla Hash).
    /// </summary>
    public string NumeroGuia { get; }

    /// <summary>
    /// Peso bruto del paquete en kilogramos.
    /// </summary>
    public double PesoKg { get; set; }

    /// <summary>
    /// Volumen ocupado en metros cúbicos.
    /// </summary>
    public double VolumenM3 { get; set; }

    /// <summary>
    /// Código postal de destino (5 dígitos numéricos).
    /// </summary>
    public int CodigoPostal { get; set; }

    /// <summary>
    /// Tipo de servicio contratado (Express o Estándar).
    /// </summary>
    public TipoServicio Servicio { get; set; }

    /// <summary>
    /// Nivel numérico de urgencia operativa (1 = baja, 5 = crítica).
    /// </summary>
    public int NivelUrgencia { get; set; }

    /// <summary>
    /// Descripción breve del contenido declarado.
    /// </summary>
    public string Descripcion { get; set; }

    /// <summary>
    /// Identificador del almacén físico donde reside guardado el paquete.
    /// </summary>
    public string AlmacenOrigenId { get; set; }

    /// <summary>
    /// Identificador del nodo destino asociado en la red logística (Punto de Recogida o centro).
    /// </summary>
    public string NodoDestinoId { get; set; }

    /// <summary>
    /// Marca temporal de registro en el sistema.
    /// </summary>
    public DateTime FechaRegistro { get; }

    /// <summary>
    /// Puntaje compuesto de prioridad para el despacho (mayor valor = mayor prioridad).
    /// </summary>
    public int PrioridadCompuesta => (Servicio == TipoServicio.Express ? 1000 : 100) + (NivelUrgencia * 50);

    /// <summary>
    /// Inicializa un nuevo paquete con validaciones de integridad física y almacén de residencia.
    /// </summary>
    public Paquete(
        string numeroGuia,
        double pesoKg,
        double volumenM3,
        int codigoPostal,
        TipoServicio servicio,
        int nivelUrgencia,
        string descripcion,
        string almacenOrigenId,
        string nodoDestinoId = "")
    {
        if (string.IsNullOrWhiteSpace(numeroGuia))
            throw new ArgumentException("El número de guía es obligatorio.", nameof(numeroGuia));
        if (pesoKg <= 0)
            throw new ArgumentOutOfRangeException(nameof(pesoKg), "El peso debe ser mayor a cero.");
        if (volumenM3 <= 0)
            throw new ArgumentOutOfRangeException(nameof(volumenM3), "El volumen debe ser mayor a cero.");
        if (codigoPostal < 0 || codigoPostal > 99999)
            throw new ArgumentOutOfRangeException(nameof(codigoPostal), "El código postal debe estar entre 00000 y 99999.");
        if (string.IsNullOrWhiteSpace(almacenOrigenId))
            throw new ArgumentException("Todo paquete debe indicar el almacén físico donde reside.", nameof(almacenOrigenId));

        NumeroGuia = numeroGuia.Trim().ToUpperInvariant();
        PesoKg = Math.Round(pesoKg, 3);
        VolumenM3 = Math.Round(volumenM3, 4);
        CodigoPostal = codigoPostal;
        Servicio = servicio;
        NivelUrgencia = Math.Clamp(nivelUrgencia, 1, 5);
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? "Paquete general" : descripcion.Trim();
        AlmacenOrigenId = almacenOrigenId.Trim().ToUpperInvariant();
        NodoDestinoId = nodoDestinoId?.Trim().ToUpperInvariant() ?? string.Empty;
        FechaRegistro = DateTime.Now;
    }

    /// <summary>
    /// Resumen legible del paquete.
    /// </summary>
    public override string ToString() =>
        $"[{NumeroGuia}] {Servicio} (U:{NivelUrgencia}) - {PesoKg:F2} kg - {AlmacenOrigenId} -> {NodoDestinoId}";
}
