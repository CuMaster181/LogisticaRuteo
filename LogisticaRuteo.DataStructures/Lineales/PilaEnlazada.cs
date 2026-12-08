using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.Lineales;

/// <summary>
/// Nodo enlazado propio de la pila de auditoría y reversión.
/// </summary>
public sealed class NodoPila<T>
{
    /// <summary>
    /// Dato almacenado en el nodo de la pila.
    /// </summary>
    public T Valor { get; }

    /// <summary>
    /// Enlace al nodo inmediatamente inferior en la pila.
    /// </summary>
    public NodoPila<T>? Siguiente { get; set; }

    /// <summary>
    /// Inicializa un nuevo nodo de pila.
    /// </summary>
    public NodoPila(T valor, NodoPila<T>? siguiente = null)
    {
        Valor = valor;
        Siguiente = siguiente;
    }
}

/// <summary>
/// Pila LIFO implementada desde cero mediante nodos enlazados (<see cref="NodoPila{T}"/>).
/// Gestiona la traza transaccional y soporta reversión controlada con validación de pila vacía y desbordamiento.
/// </summary>
public sealed class PilaEnlazada<T> : IPila<T>
{
    private NodoPila<T>? _tope;
    private int _cantidad;
    private readonly int _capacidadMaxima;

    /// <inheritdoc />
    public int Cantidad => _cantidad;

    /// <inheritdoc />
    public int CapacidadMaxima => _capacidadMaxima;

    /// <inheritdoc />
    public bool EstaVacia => _cantidad == 0;

    /// <summary>
    /// Inicializa una pila enlazada con una capacidad máxima de seguridad configurable.
    /// </summary>
    public PilaEnlazada(int capacidadMaxima = 10_000)
    {
        if (capacidadMaxima < 1)
            throw new ArgumentOutOfRangeException(nameof(capacidadMaxima), "La capacidad máxima debe ser al menos 1.");
        _capacidadMaxima = capacidadMaxima;
    }

    /// <inheritdoc />
    public void Apilar(T elemento)
    {
        if (_cantidad >= _capacidadMaxima)
            throw new DesbordamientoEstructuraException(nameof(PilaEnlazada<T>), _capacidadMaxima);

        _tope = new NodoPila<T>(elemento, _tope);
        _cantidad++;
    }

    /// <inheritdoc />
    public T Desapilar()
    {
        if (_tope is null)
            throw new EstructuraVaciaException(nameof(PilaEnlazada<T>));

        T valor = _tope.Valor;
        NodoPila<T>? nodoExtraido = _tope;
        _tope = _tope.Siguiente;
        nodoExtraido.Siguiente = null;
        _cantidad--;
        return valor;
    }

    /// <inheritdoc />
    public T Cima()
    {
        if (_tope is null)
            throw new EstructuraVaciaException(nameof(PilaEnlazada<T>));
        return _tope.Valor;
    }

    /// <inheritdoc />
    public T[] ObtenerElementos()
    {
        var elementos = new T[_cantidad];
        NodoPila<T>? actual = _tope;
        int i = 0;
        while (actual is not null)
        {
            elementos[i++] = actual.Valor;
            actual = actual.Siguiente;
        }
        return elementos;
    }

    /// <inheritdoc />
    public void Limpiar()
    {
        NodoPila<T>? actual = _tope;
        while (actual is not null)
        {
            NodoPila<T>? siguiente = actual.Siguiente;
            actual.Siguiente = null;
            actual = siguiente;
        }
        _tope = null;
        _cantidad = 0;
    }
}
