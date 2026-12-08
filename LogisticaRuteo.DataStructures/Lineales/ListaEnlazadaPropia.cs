namespace LogisticaRuteo.DataStructures.Lineales;

/// <summary>
/// Nodo simple para listas enlazadas propias con enlace hacia el siguiente elemento.
/// </summary>
public sealed class NodoLista<T>
{
    /// <summary>
    /// Dato almacenado en el nodo.
    /// </summary>
    public T Valor { get; set; }

    /// <summary>
    /// Referencia al siguiente nodo de la lista o null si es la cola.
    /// </summary>
    public NodoLista<T>? Siguiente { get; set; }

    /// <summary>
    /// Inicializa un nuevo nodo con su valor asignado.
    /// </summary>
    public NodoLista(T valor, NodoLista<T>? siguiente = null)
    {
        Valor = valor;
        Siguiente = siguiente;
    }
}

/// <summary>
/// Lista simplemente enlazada implementada desde cero mediante punteros de nodo.
/// Utilizada para encadenamiento en la Tabla Hash y listas de adyacencia del Grafo.
/// </summary>
public sealed class ListaEnlazadaPropia<T>
{
    private NodoLista<T>? _cabeza;
    private NodoLista<T>? _cola;
    private int _cantidad;

    /// <summary>
    /// Número de nodos actualmente enlazados.
    /// </summary>
    public int Cantidad => _cantidad;

    /// <summary>
    /// Referencia al nodo inicial (cabeza) de la lista para recorrido manual O(1).
    /// </summary>
    public NodoLista<T>? Cabeza => _cabeza;

    /// <summary>
    /// Inserta un elemento al inicio de la lista en tiempo O(1).
    /// </summary>
    public void AgregarAlInicio(T valor)
    {
        var nuevo = new NodoLista<T>(valor, _cabeza);
        _cabeza = nuevo;
        if (_cola is null)
            _cola = nuevo;
        _cantidad++;
    }

    /// <summary>
    /// Inserta un elemento al final de la lista en tiempo O(1).
    /// </summary>
    public void AgregarAlFinal(T valor)
    {
        var nuevo = new NodoLista<T>(valor);
        if (_cabeza is null)
        {
            _cabeza = nuevo;
            _cola = nuevo;
        }
        else
        {
            _cola!.Siguiente = nuevo;
            _cola = nuevo;
        }
        _cantidad++;
    }

    /// <summary>
    /// Busca el primer elemento que cumpla el predicado e informa las comparaciones efectuadas.
    /// </summary>
    public bool IntentarBuscar(Predicate<T> predicado, out T? resultado, out int comparaciones)
    {
        ArgumentNullException.ThrowIfNull(predicado);
        comparaciones = 0;
        NodoLista<T>? actual = _cabeza;
        while (actual is not null)
        {
            comparaciones++;
            if (predicado(actual.Valor))
            {
                resultado = actual.Valor;
                return true;
            }
            actual = actual.Siguiente;
        }

        resultado = default;
        return false;
    }

    /// <summary>
    /// Elimina la primera ocurrencia que satisfaga el predicado en tiempo O(n).
    /// </summary>
    public bool EliminarPrimeroQue(Predicate<T> predicado)
    {
        ArgumentNullException.ThrowIfNull(predicado);
        NodoLista<T>? actual = _cabeza;
        NodoLista<T>? anterior = null;

        while (actual is not null)
        {
            if (predicado(actual.Valor))
            {
                if (anterior is null)
                    _cabeza = actual.Siguiente;
                else
                    anterior.Siguiente = actual.Siguiente;

                if (actual == _cola)
                    _cola = anterior;

                _cantidad--;
                return true;
            }

            anterior = actual;
            actual = actual.Siguiente;
        }

        return false;
    }

    /// <summary>
    /// Retorna un arreglo con todos los elementos en orden secuencial.
    /// </summary>
    public T[] ObtenerTodos()
    {
        var arreglo = new T[_cantidad];
        NodoLista<T>? actual = _cabeza;
        int i = 0;
        while (actual is not null)
        {
            arreglo[i++] = actual.Valor;
            actual = actual.Siguiente;
        }
        return arreglo;
    }

    /// <summary>
    /// Desenlaza todos los nodos permitiendo la recolección de memoria.
    /// </summary>
    public void Limpiar()
    {
        NodoLista<T>? actual = _cabeza;
        while (actual is not null)
        {
            NodoLista<T>? siguiente = actual.Siguiente;
            actual.Siguiente = null;
            actual = siguiente;
        }
        _cabeza = null;
        _cola = null;
        _cantidad = 0;
    }
}
