using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.NoLineales;

/// <summary>
/// Nodo interno de un Árbol Binario de Búsqueda (ABB).
/// </summary>
public sealed class NodoABB<TKey, TValue> where TKey : IComparable<TKey>
{
    /// <summary>
    /// Clave de ordenamiento del nodo.
    /// </summary>
    public TKey Clave { get; set; }

    /// <summary>
    /// Valor asociado a la clave.
    /// </summary>
    public TValue Valor { get; set; }

    /// <summary>
    /// Subárbol izquierdo (claves estrictamente menores).
    /// </summary>
    public NodoABB<TKey, TValue>? Izquierdo { get; set; }

    /// <summary>
    /// Subárbol derecho (claves estrictamente mayores).
    /// </summary>
    public NodoABB<TKey, TValue>? Derecho { get; set; }

    /// <summary>
    /// Inicializa un nodo hoja del ABB.
    /// </summary>
    public NodoABB(TKey clave, TValue valor)
    {
        Clave = clave;
        Valor = valor;
    }
}

/// <summary>
/// Árbol Binario de Búsqueda (ABB) implementado desde cero con nodos enlazados.
/// Soporta inserción, eliminación completa (los 3 casos clásicos), búsqueda en O(log n) promedio
/// y recorridos iterativos seguros frente a desbordamiento de pila.
/// </summary>
public sealed class ArbolBinarioBusqueda<TKey, TValue> : IIndiceBusqueda<TKey, TValue>
    where TKey : IComparable<TKey>
{
    private NodoABB<TKey, TValue>? _raiz;
    private int _cantidad;

    /// <inheritdoc />
    public int Cantidad => _cantidad;

    /// <summary>
    /// Nodo raíz actual del árbol (útil para inspección estructural).
    /// </summary>
    public NodoABB<TKey, TValue>? Raiz => _raiz;

    /// <summary>
    /// Inserta un par clave-valor o actualiza el valor si la clave ya existe.
    /// Implementación iterativa para evitar desbordamiento de pila en inserciones masivas.
    /// </summary>
    public void Insertar(TKey clave, TValue valor)
    {
        ArgumentNullException.ThrowIfNull(clave);

        if (_raiz is null)
        {
            _raiz = new NodoABB<TKey, TValue>(clave, valor);
            _cantidad++;
            return;
        }

        NodoABB<TKey, TValue>? actual = _raiz;
        NodoABB<TKey, TValue>? padre = null;
        int comparacion = 0;

        while (actual is not null)
        {
            padre = actual;
            comparacion = clave.CompareTo(actual.Clave);
            if (comparacion == 0)
            {
                actual.Valor = valor;
                return;
            }
            actual = comparacion < 0 ? actual.Izquierdo : actual.Derecho;
        }

        var nuevoNodo = new NodoABB<TKey, TValue>(clave, valor);
        if (comparacion < 0)
            padre!.Izquierdo = nuevoNodo;
        else
            padre!.Derecho = nuevoNodo;

        _cantidad++;
    }

    /// <inheritdoc />
    public bool IntentarBuscar(TKey clave, out TValue? valor, out int comparaciones)
    {
        ArgumentNullException.ThrowIfNull(clave);
        comparaciones = 0;
        NodoABB<TKey, TValue>? actual = _raiz;

        while (actual is not null)
        {
            comparaciones++;
            int cmp = clave.CompareTo(actual.Clave);
            if (cmp == 0)
            {
                valor = actual.Valor;
                return true;
            }
            actual = cmp < 0 ? actual.Izquierdo : actual.Derecho;
        }

        valor = default;
        return false;
    }

    /// <inheritdoc />
    public bool ContieneClave(TKey clave) => IntentarBuscar(clave, out _, out _);

    /// <summary>
    /// Elimina una clave del ABB contemplando los 3 casos estructurales:
    /// 1) Nodo hoja, 2) Nodo con un solo hijo, 3) Nodo con dos hijos (sucesor in-orden).
    /// </summary>
    public bool Eliminar(TKey clave)
    {
        ArgumentNullException.ThrowIfNull(clave);

        NodoABB<TKey, TValue>? actual = _raiz;
        NodoABB<TKey, TValue>? padre = null;
        bool esHijoIzquierdo = false;

        while (actual is not null)
        {
            int cmp = clave.CompareTo(actual.Clave);
            if (cmp == 0)
                break;

            padre = actual;
            if (cmp < 0)
            {
                esHijoIzquierdo = true;
                actual = actual.Izquierdo;
            }
            else
            {
                esHijoIzquierdo = false;
                actual = actual.Derecho;
            }
        }

        if (actual is null)
            return false;

        // Caso 1: Nodo hoja (sin hijos)
        if (actual.Izquierdo is null && actual.Derecho is null)
        {
            ReemplazarEnPadre(padre, esHijoIzquierdo, null);
        }
        // Caso 2: Nodo con un solo hijo (derecho o izquierdo)
        else if (actual.Izquierdo is null)
        {
            ReemplazarEnPadre(padre, esHijoIzquierdo, actual.Derecho);
        }
        else if (actual.Derecho is null)
        {
            ReemplazarEnPadre(padre, esHijoIzquierdo, actual.Izquierdo);
        }
        // Caso 3: Nodo con dos hijos -> buscar sucesor in-orden (mínimo del subárbol derecho)
        else
        {
            NodoABB<TKey, TValue> padreSucesor = actual;
            NodoABB<TKey, TValue> sucesor = actual.Derecho;

            while (sucesor.Izquierdo is not null)
            {
                padreSucesor = sucesor;
                sucesor = sucesor.Izquierdo;
            }

            actual.Clave = sucesor.Clave;
            actual.Valor = sucesor.Valor;

            if (padreSucesor == actual)
                padreSucesor.Derecho = sucesor.Derecho;
            else
                padreSucesor.Izquierdo = sucesor.Derecho;
        }

        _cantidad--;
        return true;
    }

    /// <summary>
    /// Calcula la altura del árbol en niveles de forma iterativa (O(n)) sin riesgo de desbordamiento de pila.
    /// </summary>
    public int ObtenerAltura()
    {
        if (_raiz is null)
            return 0;

        var nivelActual = new ArregloDinamicoPropio<NodoABB<TKey, TValue>>(16);
        nivelActual.Agregar(_raiz);
        int altura = 0;

        while (nivelActual.Cantidad > 0)
        {
            altura++;
            var siguienteNivel = new ArregloDinamicoPropio<NodoABB<TKey, TValue>>(nivelActual.Cantidad * 2);
            for (int i = 0; i < nivelActual.Cantidad; i++)
            {
                NodoABB<TKey, TValue> nodo = nivelActual[i];
                if (nodo.Izquierdo is not null)
                    siguienteNivel.Agregar(nodo.Izquierdo);
                if (nodo.Derecho is not null)
                    siguienteNivel.Agregar(nodo.Derecho);
            }
            nivelActual = siguienteNivel;
        }

        return altura;
    }

    /// <summary>
    /// Recorrido InOrden (Izquierdo - Raíz - Derecho), devolviendo valores ordenados por clave.
    /// </summary>
    public TValue[] RecorrerInOrden()
    {
        var resultado = new TValue[_cantidad];
        if (_raiz is null)
            return resultado;

        var pila = new PilaEnlazada<NodoABB<TKey, TValue>>(Math.Max(16, _cantidad));
        NodoABB<TKey, TValue>? actual = _raiz;
        int idx = 0;

        while (actual is not null || !pila.EstaVacia)
        {
            while (actual is not null)
            {
                pila.Apilar(actual);
                actual = actual.Izquierdo;
            }

            actual = pila.Desapilar();
            resultado[idx++] = actual.Valor;
            actual = actual.Derecho;
        }

        return resultado;
    }

    /// <summary>
    /// Recorrido PreOrden (Raíz - Izquierdo - Derecho).
    /// </summary>
    public TValue[] RecorrerPreOrden()
    {
        var resultado = new TValue[_cantidad];
        if (_raiz is null)
            return resultado;

        var pila = new PilaEnlazada<NodoABB<TKey, TValue>>(Math.Max(16, _cantidad));
        pila.Apilar(_raiz);
        int idx = 0;

        while (!pila.EstaVacia)
        {
            NodoABB<TKey, TValue> actual = pila.Desapilar();
            resultado[idx++] = actual.Valor;

            if (actual.Derecho is not null)
                pila.Apilar(actual.Derecho);
            if (actual.Izquierdo is not null)
                pila.Apilar(actual.Izquierdo);
        }

        return resultado;
    }

    /// <summary>
    /// Recorrido PostOrden (Izquierdo - Derecho - Raíz).
    /// </summary>
    public TValue[] RecorrerPostOrden()
    {
        var resultado = new TValue[_cantidad];
        if (_raiz is null)
            return resultado;

        var pila1 = new PilaEnlazada<NodoABB<TKey, TValue>>(Math.Max(16, _cantidad));
        var pila2 = new PilaEnlazada<NodoABB<TKey, TValue>>(Math.Max(16, _cantidad));
        pila1.Apilar(_raiz);

        while (!pila1.EstaVacia)
        {
            NodoABB<TKey, TValue> actual = pila1.Desapilar();
            pila2.Apilar(actual);

            if (actual.Izquierdo is not null)
                pila1.Apilar(actual.Izquierdo);
            if (actual.Derecho is not null)
                pila1.Apilar(actual.Derecho);
        }

        int idx = 0;
        while (!pila2.EstaVacia)
            resultado[idx++] = pila2.Desapilar().Valor;

        return resultado;
    }

    /// <inheritdoc />
    public void Limpiar()
    {
        _raiz = null;
        _cantidad = 0;
    }

    private void ReemplazarEnPadre(NodoABB<TKey, TValue>? padre, bool esHijoIzquierdo, NodoABB<TKey, TValue>? reemplazo)
    {
        if (padre is null)
            _raiz = reemplazo;
        else if (esHijoIzquierdo)
            padre.Izquierdo = reemplazo;
        else
            padre.Derecho = reemplazo;
    }
}
