using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.Lineales;

/// <summary>
/// Cola de prioridad implementada desde cero mediante un Montículo Binario (Binary Heap)
/// sobre un arreglo dinámico propio.
/// Convención del comparador: <c>comparador(a, b) &lt; 0</c> indica que <c>a</c> tiene mayor prioridad
/// que <c>b</c> y debe flotar hacia la raíz.
/// </summary>
public sealed class ColaPrioridadHeap<T> : IColaPrioridad<T>
{
    private T[] _heap;
    private int _cantidad;
    private readonly Comparison<T> _comparador;
    private readonly int _capacidadInicial;
    private readonly int _capacidadMaxima;

    /// <inheritdoc />
    public int Cantidad => _cantidad;

    /// <inheritdoc />
    public int Capacidad => _heap.Length;

    /// <summary>
    /// Capacidad máxima permitida para el montículo.
    /// </summary>
    public int CapacidadMaxima => _capacidadMaxima;

    /// <inheritdoc />
    public bool EstaVacia => _cantidad == 0;

    /// <summary>
    /// Inicializa un montículo binario usando un comparador explícito.
    /// </summary>
    public ColaPrioridadHeap(
        Comparison<T> comparador,
        int capacidadInicial = 16,
        int capacidadMaxima = 1_000_000)
    {
        _comparador = comparador ?? throw new ArgumentNullException(nameof(comparador));
        if (capacidadInicial < 1)
            throw new ArgumentOutOfRangeException(nameof(capacidadInicial), "La capacidad inicial debe ser al menos 1.");
        if (capacidadMaxima < capacidadInicial)
            throw new ArgumentOutOfRangeException(nameof(capacidadMaxima), "La capacidad máxima debe ser mayor o igual a la inicial.");

        _capacidadInicial = capacidadInicial;
        _capacidadMaxima = capacidadMaxima;
        _heap = new T[capacidadInicial];
        _cantidad = 0;
    }

    /// <summary>
    /// Inserta un nuevo elemento en el montículo y restaura la propiedad de orden en O(log n).
    /// </summary>
    public void Encolar(T elemento)
    {
        if (_cantidad >= _capacidadMaxima)
            throw new DesbordamientoEstructuraException(nameof(ColaPrioridadHeap<T>), _capacidadMaxima);

        if (_cantidad == _heap.Length)
        {
            int nuevaCapacidad = Math.Min(_capacidadMaxima, _heap.Length * 2);
            Redimensionar(nuevaCapacidad);
        }

        _heap[_cantidad] = elemento;
        Flotar(_cantidad);
        _cantidad++;
    }

    /// <summary>
    /// Extrae el elemento de máxima prioridad (raíz del montículo) y reequilibra en O(log n).
    /// </summary>
    public T Desencolar()
    {
        if (_cantidad == 0)
            throw new EstructuraVaciaException(nameof(ColaPrioridadHeap<T>));

        T cima = _heap[0];
        _cantidad--;
        if (_cantidad > 0)
        {
            _heap[0] = _heap[_cantidad];
            _heap[_cantidad] = default!;
            Hundir(0);
        }
        else
        {
            _heap[0] = default!;
        }

        if (_cantidad > 0 && _cantidad <= _heap.Length / 4 && _heap.Length / 2 >= _capacidadInicial)
            Redimensionar(_heap.Length / 2);

        return cima;
    }

    /// <inheritdoc />
    public T Cima()
    {
        if (_cantidad == 0)
            throw new EstructuraVaciaException(nameof(ColaPrioridadHeap<T>));
        return _heap[0];
    }

    /// <summary>
    /// Elimina el primer elemento que coincida con un predicado (útil para rollback) en O(n).
    /// </summary>
    public bool EliminarSi(Predicate<T> predicado, out T? eliminado)
    {
        ArgumentNullException.ThrowIfNull(predicado);
        for (int i = 0; i < _cantidad; i++)
        {
            if (predicado(_heap[i]))
            {
                eliminado = _heap[i];
                _cantidad--;
                if (i < _cantidad)
                {
                    _heap[i] = _heap[_cantidad];
                    _heap[_cantidad] = default!;
                    Flotar(i);
                    Hundir(i);
                }
                else
                {
                    _heap[_cantidad] = default!;
                }
                return true;
            }
        }

        eliminado = default;
        return false;
    }

    /// <inheritdoc />
    public T[] ObtenerVistaOrdenada()
    {
        if (_cantidad == 0)
            return [];

        // Clonamos el arreglo a una instancia temporal de nuestro propio montículo para extraer en orden sin mutar el original.
        var copia = new ColaPrioridadHeap<T>(_comparador, Math.Max(1, _cantidad), _capacidadMaxima);
        for (int i = 0; i < _cantidad; i++)
            copia._heap[i] = _heap[i];
        copia._cantidad = _cantidad;

        var resultado = new T[_cantidad];
        int idx = 0;
        while (!copia.EstaVacia)
            resultado[idx++] = copia.Desencolar();

        return resultado;
    }

    /// <inheritdoc />
    public void Limpiar()
    {
        for (int i = 0; i < _cantidad; i++)
            _heap[i] = default!;
        _cantidad = 0;
        _heap = new T[_capacidadInicial];
    }

    private void Flotar(int indice)
    {
        while (indice > 0)
        {
            int padre = (indice - 1) / 2;
            if (_comparador(_heap[indice], _heap[padre]) < 0)
            {
                Intercambiar(indice, padre);
                indice = padre;
            }
            else
            {
                break;
            }
        }
    }

    private void Hundir(int indice)
    {
        while (true)
        {
            int izquierdo = (2 * indice) + 1;
            int derecho = izquierdo + 1;
            int mejor = indice;

            if (izquierdo < _cantidad && _comparador(_heap[izquierdo], _heap[mejor]) < 0)
                mejor = izquierdo;

            if (derecho < _cantidad && _comparador(_heap[derecho], _heap[mejor]) < 0)
                mejor = derecho;

            if (mejor == indice)
                break;

            Intercambiar(indice, mejor);
            indice = mejor;
        }
    }

    private void Intercambiar(int i, int j)
    {
        (_heap[i], _heap[j]) = (_heap[j], _heap[i]);
    }

    private void Redimensionar(int nuevaCapacidad)
    {
        var nuevoHeap = new T[nuevaCapacidad];
        for (int i = 0; i < _cantidad; i++)
            nuevoHeap[i] = _heap[i];
        _heap = nuevoHeap;
    }
}
