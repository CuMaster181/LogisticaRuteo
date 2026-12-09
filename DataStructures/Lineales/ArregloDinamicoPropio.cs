using LogisticaRuteo.Domain.Exceptions;

namespace LogisticaRuteo.DataStructures.Lineales;

/// <summary>
/// Arreglo dinámico genérico implementado desde cero con control explícito de capacidad,
/// factor de crecimiento 2x y reducción controlada de memoria.
/// </summary>
public sealed class ArregloDinamicoPropio<T>
{
    private T[] _elementos;
    private int _cantidad;
    private readonly int _capacidadMinima;

    /// <summary>
    /// Cantidad actual de elementos almacenados.
    /// </summary>
    public int Cantidad => _cantidad;

    /// <summary>
    /// Capacidad física asignada actualmente en el arreglo subyacente.
    /// </summary>
    public int Capacidad => _elementos.Length;

    /// <summary>
    /// Número de redimensionamientos realizados durante la vida de la instancia.
    /// </summary>
    public int TotalRedimensionamientos { get; private set; }

    /// <summary>
    /// Inicializa el arreglo dinámico con una capacidad inicial específica.
    /// </summary>
    public ArregloDinamicoPropio(int capacidadInicial = 16)
    {
        if (capacidadInicial < 1)
            throw new ArgumentOutOfRangeException(nameof(capacidadInicial), "La capacidad inicial debe ser al menos 1.");

        _capacidadMinima = capacidadInicial;
        _elementos = new T[capacidadInicial];
        _cantidad = 0;
    }

    /// <summary>
    /// Acceso indexado directo en tiempo O(1).
    /// </summary>
    public T this[int indice]
    {
        get
        {
            if (indice < 0 || indice >= _cantidad)
                throw new ArgumentOutOfRangeException(nameof(indice), $"Índice {indice} fuera de rango [0, {_cantidad - 1}].");
            return _elementos[indice];
        }
        set
        {
            if (indice < 0 || indice >= _cantidad)
                throw new ArgumentOutOfRangeException(nameof(indice), $"Índice {indice} fuera de rango [0, {_cantidad - 1}].");
            _elementos[indice] = value;
        }
    }

    /// <summary>
    /// Agrega un elemento al final en tiempo O(1) amortizado.
    /// </summary>
    public void Agregar(T elemento)
    {
        if (_cantidad == _elementos.Length)
            Redimensionar(_elementos.Length * 2);

        _elementos[_cantidad++] = elemento;
    }

    /// <summary>
    /// Inserta un elemento en una posición específica desplazando los posteriores en O(n).
    /// </summary>
    public void InsertarEn(int indice, T elemento)
    {
        if (indice < 0 || indice > _cantidad)
            throw new ArgumentOutOfRangeException(nameof(indice));

        if (_cantidad == _elementos.Length)
            Redimensionar(_elementos.Length * 2);

        for (int i = _cantidad; i > indice; i--)
            _elementos[i] = _elementos[i - 1];

        _elementos[indice] = elemento;
        _cantidad++;
    }

    /// <summary>
    /// Elimina el elemento en la posición indicada y compacta el arreglo en O(n).
    /// </summary>
    public T RemoverEn(int indice)
    {
        if (_cantidad == 0)
            throw new EstructuraVaciaException(nameof(ArregloDinamicoPropio<T>));
        if (indice < 0 || indice >= _cantidad)
            throw new ArgumentOutOfRangeException(nameof(indice));

        T eliminado = _elementos[indice];
        for (int i = indice; i < _cantidad - 1; i++)
            _elementos[i] = _elementos[i + 1];

        _elementos[--_cantidad] = default!;

        if (_cantidad > 0 && _cantidad <= _elementos.Length / 4 && _elementos.Length / 2 >= _capacidadMinima)
            Redimensionar(_elementos.Length / 2);

        return eliminado;
    }

    /// <summary>
    /// Busca el índice de la primera coincidencia que satisfaga el predicado dado.
    /// </summary>
    public int BuscarIndice(Predicate<T> predicado)
    {
        ArgumentNullException.ThrowIfNull(predicado);
        for (int i = 0; i < _cantidad; i++)
        {
            if (predicado(_elementos[i]))
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Devuelve una copia exacta en un nuevo arreglo del tamaño lógico actual.
    /// </summary>
    public T[] ObtenerCopiaArreglo()
    {
        var copia = new T[_cantidad];
        for (int i = 0; i < _cantidad; i++)
            copia[i] = _elementos[i];
        return copia;
    }

    /// <summary>
    /// Libera las referencias almacenadas y restaura la capacidad mínima.
    /// </summary>
    public void Limpiar()
    {
        for (int i = 0; i < _cantidad; i++)
            _elementos[i] = default!;
        _cantidad = 0;
        _elementos = new T[_capacidadMinima];
    }

    private void Redimensionar(int nuevaCapacidad)
    {
        var nuevo = new T[nuevaCapacidad];
        for (int i = 0; i < _cantidad; i++)
            nuevo[i] = _elementos[i];
        _elementos = nuevo;
        TotalRedimensionamientos++;
    }
}
