namespace LogisticaRuteo.Domain.Exceptions;

/// <summary>
/// Excepción base del dominio logístico para errores de reglas de negocio.
/// </summary>
public class LogisticaException : Exception
{
    /// <summary>
    /// Inicializa una nueva instancia con un mensaje descriptivo.
    /// </summary>
    public LogisticaException(string message) : base(message) { }

    /// <summary>
    /// Inicializa una nueva instancia con un mensaje descriptivo y excepción interna.
    /// </summary>
    public LogisticaException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Excepción lanzada al intentar consultar o extraer elementos de una estructura de datos vacía.
/// Hereda de <see cref="InvalidOperationException"/> para compatibilidad estándar.
/// </summary>
public sealed class EstructuraVaciaException : InvalidOperationException
{
    /// <summary>
    /// Nombre de la estructura que originó la excepción.
    /// </summary>
    public string NombreEstructura { get; }

    /// <summary>
    /// Inicializa una nueva instancia indicando la estructura vacía.
    /// </summary>
    public EstructuraVaciaException(string nombreEstructura, string? message = null)
        : base(message ?? $"La estructura '{nombreEstructura}' se encuentra vacía; no es posible extraer o consultar elementos.")
    {
        NombreEstructura = nombreEstructura;
    }
}

/// <summary>
/// Excepción lanzada cuando una estructura con capacidad acotada alcanza su límite máximo.
/// </summary>
public sealed class DesbordamientoEstructuraException : InvalidOperationException
{
    /// <summary>
    /// Capacidad máxima permitida por la estructura.
    /// </summary>
    public int CapacidadMaxima { get; }

    /// <summary>
    /// Inicializa una nueva instancia detallando la capacidad alcanzada.
    /// </summary>
    public DesbordamientoEstructuraException(string nombreEstructura, int capacidadMaxima)
        : base($"Desbordamiento en '{nombreEstructura}': se alcanzó la capacidad máxima de {capacidadMaxima} elementos.")
    {
        CapacidadMaxima = capacidadMaxima;
    }
}

/// <summary>
/// Excepción lanzada cuando la asignación de carga supera el peso o volumen máximo de un vehículo.
/// </summary>
public sealed class CapacidadVehiculoExcedidaException : LogisticaException
{
    /// <summary>
    /// Identificador del vehículo afectado.
    /// </summary>
    public string VehiculoId { get; }

    /// <summary>
    /// Inicializa una nueva instancia con el detalle del exceso de capacidad.
    /// </summary>
    public CapacidadVehiculoExcedidaException(string vehiculoId, string message)
        : base(message)
    {
        VehiculoId = vehiculoId;
    }
}

/// <summary>
/// Excepción lanzada cuando se intenta despachar un paquete desde un almacén en el cual no reside físicamente.
/// </summary>
public sealed class AlmacenOrigenInvalidoException : LogisticaException
{
    /// <summary>
    /// Número de guía del paquete involucrado.
    /// </summary>
    public string NumeroGuia { get; }

    /// <summary>
    /// Almacén seleccionado erróneamente por el usuario.
    /// </summary>
    public string AlmacenSeleccionadoId { get; }

    /// <summary>
    /// Almacén real donde reside físicamente el paquete.
    /// </summary>
    public string AlmacenRealId { get; }

    /// <summary>
    /// Inicializa una nueva instancia indicando el almacén correcto de residencia.
    /// </summary>
    public AlmacenOrigenInvalidoException(string numeroGuia, string almacenSeleccionadoId, string almacenRealId)
        : base($"El paquete '{numeroGuia}' NO se encuentra en el almacén '{almacenSeleccionadoId}'; reside físicamente en '{almacenRealId}'.")
    {
        NumeroGuia = numeroGuia;
        AlmacenSeleccionadoId = almacenSeleccionadoId;
        AlmacenRealId = almacenRealId;
    }
}

/// <summary>
/// Excepción lanzada al intentar registrar una clave o identificador duplicado.
/// </summary>
public sealed class ElementoDuplicadoException : LogisticaException
{
    /// <summary>
    /// Clave duplicada que provocó el conflicto.
    /// </summary>
    public string Clave { get; }

    /// <summary>
    /// Inicializa una nueva instancia con la clave duplicada.
    /// </summary>
    public ElementoDuplicadoException(string clave, string? message = null)
        : base(message ?? $"Ya existe un elemento registrado con la clave '{clave}'.")
    {
        Clave = clave;
    }
}

/// <summary>
/// Excepción lanzada cuando un recurso o clave solicitada no existe en la estructura.
/// </summary>
public sealed class ElementoNoEncontradoException : LogisticaException
{
    /// <summary>
    /// Clave buscada que no fue localizada.
    /// </summary>
    public string Clave { get; }

    /// <summary>
    /// Inicializa una nueva instancia con la clave no encontrada.
    /// </summary>
    public ElementoNoEncontradoException(string clave, string? message = null)
        : base(message ?? $"No se encontró ningún elemento con la clave '{clave}'.")
    {
        Clave = clave;
    }
}

/// <summary>
/// Excepción de dominio para escenarios donde no existe ruta conectada entre origen y destino.
/// </summary>
public sealed class RutaNoEncontradaException : LogisticaException
{
    /// <summary>
    /// Identificador del nodo de origen.
    /// </summary>
    public string OrigenId { get; }

    /// <summary>
    /// Identificador del nodo de destino.
    /// </summary>
    public string DestinoId { get; }

    /// <summary>
    /// Inicializa una nueva instancia con los nodos desconectados.
    /// </summary>
    public RutaNoEncontradaException(string origenId, string destinoId)
        : base($"No existe una ruta conectada entre el nodo '{origenId}' y el nodo '{destinoId}'.")
    {
        OrigenId = origenId;
        DestinoId = destinoId;
    }
}

/// <summary>
/// Se lanza cuando la combinación almacén origen / punto destino no permite generar una ruta
/// (no hay paquetes pendientes con ese destino en el almacén seleccionado).
/// </summary>
public sealed class SeleccionRutaInvalidaException : LogisticaException
{
    /// <summary>
    /// Crea la excepción con el mensaje de validación para la interfaz.
    /// </summary>
    public SeleccionRutaInvalidaException(string message) : base(message) { }
}

/// <summary>
/// Se lanza cuando se intenta revertir una operación que ya no puede deshacerse.
/// </summary>
public sealed class OperacionNoReversibleException : LogisticaException
{
    /// <summary>
    /// Identificador de la guía cuya operación no puede revertirse.
    /// </summary>
    public string NumeroGuia { get; }

    /// <summary>
    /// Inicializa la excepción con la guía y el motivo de la restricción.
    /// </summary>
    public OperacionNoReversibleException(string numeroGuia, string message) : base(message)
    {
        NumeroGuia = numeroGuia;
    }
}

/// <summary>
/// Se lanza al intentar eliminar un nodo de la red que aún tiene paquetes activos asociados
/// (almacenados físicamente en él o con destino hacia él). Indica si se requiere un nodo de reemplazo.
/// </summary>
public sealed class NodoConPaquetesException : LogisticaException
{
    /// <summary>
    /// Identificador del nodo que se intentó eliminar.
    /// </summary>
    public string NodoId { get; }

    /// <summary>
    /// Cantidad de paquetes activos almacenados físicamente en el nodo.
    /// </summary>
    public int PaquetesAlmacenados { get; }

    /// <summary>
    /// Cantidad de paquetes activos con destino hacia el nodo.
    /// </summary>
    public int PaquetesConDestino { get; }

    /// <summary>
    /// Verdadero si los paquetes con destino pueden reasignarse a otro nodo indicando un reemplazo.
    /// </summary>
    public bool RequiereReemplazo { get; }

    /// <summary>
    /// Inicializa la excepción con el detalle de paquetes bloqueantes.
    /// </summary>
    public NodoConPaquetesException(string nodoId, int paquetesAlmacenados, int paquetesConDestino, bool requiereReemplazo, string message)
        : base(message)
    {
        NodoId = nodoId;
        PaquetesAlmacenados = paquetesAlmacenados;
        PaquetesConDestino = paquetesConDestino;
        RequiereReemplazo = requiereReemplazo;
    }
}
