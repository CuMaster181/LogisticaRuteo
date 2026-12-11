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
    /// Pedido recién ingresado en el buffer de recepción del almacén.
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
/// Jerarquía logística de 4 niveles dentro del grafo ponderado de distribución:
/// Almacén -> Centro de Clasificación -> Centro de Distribución -> Punto de Recogida.
/// </summary>
public enum TipoNodo
{
    /// <summary>
    /// Nivel 1: Almacén donde se encuentran guardados físicamente los paquetes.
    /// </summary>
    Almacen = 0,

    /// <summary>
    /// Nivel 2: Centro más cercano al almacén donde se clasifica el destino del paquete.
    /// </summary>
    CentroClasificacion = 1,

    /// <summary>
    /// Nivel 3: Nodo intermedio que canaliza los envíos hacia las zonas de entrega.
    /// </summary>
    CentroDistribucion = 2,

    /// <summary>
    /// Nivel 4: Punto final de recogida donde se entrega el paquete al cliente.
    /// </summary>
    PuntoRecogida = 3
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
    /// Despacho consolidado en ruta para vehículo asignado.
    /// </summary>
    DespachoRuta = 4,

    /// <summary>
    /// Entrega de un paquete en su destino final, desde el camión que lo transportaba.
    /// </summary>
    Entrega = 5
}

/// <summary>
/// Utilidades de presentación para los niveles de la jerarquía logística.
/// </summary>
public static class TipoNodoExtensiones
{
    /// <summary>
    /// Etiqueta legible en español del nivel de la red logística.
    /// </summary>
    public static string Etiqueta(this TipoNodo tipo) => tipo switch
    {
        TipoNodo.Almacen => "Almacén",
        TipoNodo.CentroClasificacion => "Centro de Clasificación",
        TipoNodo.CentroDistribucion => "Centro de Distribución",
        TipoNodo.PuntoRecogida => "Punto de Recogida",
        _ => tipo.ToString()
    };
}
