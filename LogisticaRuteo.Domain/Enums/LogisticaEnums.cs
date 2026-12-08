namespace LogisticaRuteo.Domain.Enums;

/// <summary>
/// Clasificación del nivel de servicio de un envío logístico.
/// </summary>
public enum TipoServicio
{
    /// <summary>
    /// Servicio estándar con prioridad normal de despacho.
    /// </summary>
    Estandar = 1,

    /// <summary>
    /// Servicio prioritario Express con preferencia en cola de despacho.
    /// </summary>
    Express = 2
}

/// <summary>
/// Estados del ciclo de vida de un pedido dentro del sistema logístico.
/// </summary>
public enum EstadoPedido
{
    /// <summary>
    /// Pedido recién ingresado en el buffer de recepción.
    /// </summary>
    EnRecepcion = 0,

    /// <summary>
    /// Pedido clasificado y en espera dentro de la cola de prioridad.
    /// </summary>
    EnColaDespacho = 1,

    /// <summary>
    /// Pedido asignado a un vehículo de la flota de distribución.
    /// </summary>
    AsignadoAVehiculo = 2,

    /// <summary>
    /// Pedido en tránsito hacia su destino final.
    /// </summary>
    EnTransito = 3,

    /// <summary>
    /// Pedido entregado exitosamente al destinatario.
    /// </summary>
    Entregado = 4,

    /// <summary>
    /// Pedido cancelado o revertido administrativamente.
    /// </summary>
    Cancelado = 5
}

/// <summary>
/// Tipo de nodo topológico dentro de la red logística ponderada.
/// </summary>
public enum TipoNodo
{
    /// <summary>
    /// Almacén central de origen y consolidación principal.
    /// </summary>
    AlmacenCentral = 0,

    /// <summary>
    /// Centro intermedio de acopio y transferencia regional.
    /// </summary>
    CentroAcopio = 1,

    /// <summary>
    /// Domicilio o punto final de entrega al cliente.
    /// </summary>
    DomicilioEntrega = 2
}

/// <summary>
/// Criterios disponibles para el ordenamiento masivo de lotes de paquetería.
/// </summary>
public enum CriterioOrdenamiento
{
    /// <summary>
    /// Ordenar por peso en kilogramos ascendente.
    /// </summary>
    Peso = 0,

    /// <summary>
    /// Ordenar por código postal de destino ascendente.
    /// </summary>
    CodigoPostal = 1,

    /// <summary>
    /// Ordenar por urgencia/prioridad (Express y nivel de urgencia descendente).
    /// </summary>
    Urgencia = 2
}

/// <summary>
/// Categoría de operación registrada en la pila transaccional de auditoría.
/// </summary>
public enum TipoOperacionTraza
{
    /// <summary>
    /// Alta inicial de pedido en el buffer de recepción.
    /// </summary>
    RegistroPedido = 0,

    /// <summary>
    /// Transferencia de pedido a la cola de prioridad.
    /// </summary>
    EncoladoDespacho = 1,

    /// <summary>
    /// Asignación de un pedido a un vehículo de flota.
    /// </summary>
    AsignacionVehiculo = 2,

    /// <summary>
    /// Transición explícita de estado de un pedido.
    /// </summary>
    CambioEstado = 3,

    /// <summary>
    /// Despacho de ruta para vehículo asignado.
    /// </summary>
    DespachoRuta = 4
}
