using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.NoLineales;

/// <summary>
/// Par clave-valor almacenado en cada nodo de las cubetas encadenadas de la Tabla Hash.
/// </summary>
public sealed class EntradaHash<TKey, TValue>
{
    /// <summary>
    /// Clave indexada.
    /// </summary>
    public TKey Clave { get; }

    /// <summary>
    /// Valor asociado a la clave.
    /// </summary>
    public TValue Valor { get; set; }

    /// <summary>
    /// Inicializa una entrada de tabla de dispersión.
    /// </summary>
    public EntradaHash(TKey clave, TValue valor)
    {
        Clave = clave;
        Valor = valor;
    }
}

/// <summary>
/// Tabla de Dispersión (Hash Table) implementada desde cero con función hash polinomial/multiplicativa propia,
/// resolución de colisiones por encadenamiento separado usando <see cref="ListaEnlazadaPropia{T}"/>
/// y rehashing dinámico al superar el factor de carga umbral (0.75).
/// </summary>
public sealed class TablaHash<TKey, TValue> : IIndiceBusqueda<TKey, TValue>
    where TKey : IComparable<TKey>
{
    private const double FactorCargaMaximo = 0.75;
    private ListaEnlazadaPropia<EntradaHash<TKey, TValue>>[] _cubetas;
    private int _cantidad;
    private readonly Func<TKey, int>? _funcionHashPersonalizada;

    /// <inheritdoc />
    public int Cantidad => _cantidad;

    /// <summary>
    /// Capacidad actual en número de cubetas (siempre un número primo).
    /// </summary>
    public int CapacidadCubetas => _cubetas.Length;

    /// <summary>
    /// Conteo acumulado de inserciones que cayeron en cubetas ya ocupadas.
    /// </summary>
    public long ColisionesTotales { get; private set; }

    /// <summary>
    /// Número de expansiones de tabla (rehashings) ejecutadas.
    /// </summary>
    public int TotalRehashings { get; private set; }

    /// <summary>
    /// Factor de carga actual de la tabla.
    /// </summary>
    public double FactorCarga => _cubetas.Length > 0 ? (double)_cantidad / _cubetas.Length : 0;

    /// <summary>
    /// Inicializa la tabla hash con una capacidad inicial prima y opcionalmente una función hash inyectada.
    /// </summary>
    public TablaHash(int capacidadInicial = 17, Func<TKey, int>? funcionHashPersonalizada = null)
    {
        if (capacidadInicial < 3)
            capacidadInicial = 3;

        int capacidadPrima = ObtenerSiguientePrimo(capacidadInicial);
        _cubetas = CrearArregloCubetas(capacidadPrima);
        _funcionHashPersonalizada = funcionHashPersonalizada;
    }

    /// <inheritdoc />
    public void Insertar(TKey clave, TValue valor)
    {
        ArgumentNullException.ThrowIfNull(clave);

        if ((double)(_cantidad + 1) / _cubetas.Length > FactorCargaMaximo)
            Rehash();

        int indice = CalcularIndiceCubeta(clave, _cubetas.Length);
        ListaEnlazadaPropia<EntradaHash<TKey, TValue>> cubeta = _cubetas[indice];

        // Verificar si la clave ya existe para actualizarla sin duplicar
        NodoLista<EntradaHash<TKey, TValue>>? nodo = cubeta.Cabeza;
        while (nodo is not null)
        {
            if (clave.CompareTo(nodo.Valor.Clave) == 0)
            {
                nodo.Valor.Valor = valor;
                return;
            }
            nodo = nodo.Siguiente;
        }

        if (cubeta.Cantidad > 0)
            ColisionesTotales++;

        cubeta.AgregarAlFinal(new EntradaHash<TKey, TValue>(clave, valor));
        _cantidad++;
    }

    /// <inheritdoc />
    public bool IntentarBuscar(TKey clave, out TValue? valor, out int comparaciones)
    {
        ArgumentNullException.ThrowIfNull(clave);
        int indice = CalcularIndiceCubeta(clave, _cubetas.Length);
        ListaEnlazadaPropia<EntradaHash<TKey, TValue>> cubeta = _cubetas[indice];

        comparaciones = 0;
        NodoLista<EntradaHash<TKey, TValue>>? nodo = cubeta.Cabeza;
        while (nodo is not null)
        {
            comparaciones++;
            if (clave.CompareTo(nodo.Valor.Clave) == 0)
            {
                valor = nodo.Valor.Valor;
                return true;
            }
            nodo = nodo.Siguiente;
        }

        if (comparaciones == 0)
            comparaciones = 1; // Al menos el acceso directo a la cubeta vacía

        valor = default;
        return false;
    }

    /// <inheritdoc />
    public bool ContieneClave(TKey clave) => IntentarBuscar(clave, out _, out _);

    /// <inheritdoc />
    public bool Eliminar(TKey clave)
    {
        ArgumentNullException.ThrowIfNull(clave);
        int indice = CalcularIndiceCubeta(clave, _cubetas.Length);
        ListaEnlazadaPropia<EntradaHash<TKey, TValue>> cubeta = _cubetas[indice];

        bool eliminado = cubeta.EliminarPrimeroQue(entrada => clave.CompareTo(entrada.Clave) == 0);
        if (eliminado)
            _cantidad--;
        return eliminado;
    }

    /// <summary>
    /// Devuelve todos los valores almacenados actualmente en la tabla hash.
    /// </summary>
    public TValue[] ObtenerTodosLosValores()
    {
        var valores = new TValue[_cantidad];
        int idx = 0;
        for (int i = 0; i < _cubetas.Length; i++)
        {
            NodoLista<EntradaHash<TKey, TValue>>? actual = _cubetas[i].Cabeza;
            while (actual is not null)
            {
                valores[idx++] = actual.Valor.Valor;
                actual = actual.Siguiente;
            }
        }
        return valores;
    }

    /// <summary>
    /// Devuelve métricas detalladas de dispersión, factor de carga y colisiones.
    /// </summary>
    public EstadisticasHash ObtenerEstadisticas()
    {
        int maxCubeta = 0;
        int ocupadas = 0;
        for (int i = 0; i < _cubetas.Length; i++)
        {
            int len = _cubetas[i].Cantidad;
            if (len > 0)
            {
                ocupadas++;
                if (len > maxCubeta)
                    maxCubeta = len;
            }
        }

        return new EstadisticasHash
        {
            CantidadElementos = _cantidad,
            CapacidadCubetas = _cubetas.Length,
            FactorCarga = Math.Round(FactorCarga, 4),
            ColisionesTotales = ColisionesTotales,
            LongitudMaximaCubeta = maxCubeta,
            CubetasOcupadas = ocupadas,
            TotalRehashings = TotalRehashings
        };
    }

    /// <inheritdoc />
    public void Limpiar()
    {
        for (int i = 0; i < _cubetas.Length; i++)
            _cubetas[i].Limpiar();
        _cantidad = 0;
        ColisionesTotales = 0;
    }

    /// <summary>
    /// Función hash propia polinomial (base 31) combinada con dispersión multiplicativa de Knuth.
    /// </summary>
    private int CalcularIndiceCubeta(TKey clave, int totalCubetas)
    {
        if (_funcionHashPersonalizada is not null)
        {
            int hashCustom = _funcionHashPersonalizada(clave) & 0x7FFFFFFF;
            return hashCustom % totalCubetas;
        }

        uint hash;
        if (clave is string texto)
        {
            // Hash polinomial sobre caracteres (base prima 31) + constante áurea de Knuth
            unchecked
            {
                uint poli = 2166136261u;
                for (int i = 0; i < texto.Length; i++)
                    poli = (poli * 31u) + texto[i];
                hash = poli * 2654435761u;
            }
        }
        else
        {
            unchecked
            {
                uint raw = (uint)clave.GetHashCode();
                hash = (raw ^ (raw >> 16)) * 2654435761u;
            }
        }

        return (int)(hash % (uint)totalCubetas);
    }

    private void Rehash()
    {
        int nuevaCapacidad = ObtenerSiguientePrimo((_cubetas.Length * 2) + 1);
        var nuevasCubetas = CrearArregloCubetas(nuevaCapacidad);

        for (int i = 0; i < _cubetas.Length; i++)
        {
            NodoLista<EntradaHash<TKey, TValue>>? nodo = _cubetas[i].Cabeza;
            while (nodo is not null)
            {
                int nuevoIndice = CalcularIndiceCubeta(nodo.Valor.Clave, nuevaCapacidad);
                if (nuevasCubetas[nuevoIndice].Cantidad > 0)
                    ColisionesTotales++;
                nuevasCubetas[nuevoIndice].AgregarAlFinal(nodo.Valor);
                nodo = nodo.Siguiente;
            }
        }

        _cubetas = nuevasCubetas;
        TotalRehashings++;
    }

    private static ListaEnlazadaPropia<EntradaHash<TKey, TValue>>[] CrearArregloCubetas(int capacidad)
    {
        var cubetas = new ListaEnlazadaPropia<EntradaHash<TKey, TValue>>[capacidad];
        for (int i = 0; i < capacidad; i++)
            cubetas[i] = new ListaEnlazadaPropia<EntradaHash<TKey, TValue>>();
        return cubetas;
    }

    private static int ObtenerSiguientePrimo(int minimo)
    {
        int candidato = minimo % 2 == 0 ? minimo + 1 : minimo;
        while (!EsPrimo(candidato))
            candidato += 2;
        return candidato;
    }

    private static bool EsPrimo(int n)
    {
        if (n <= 1) return false;
        if (n <= 3) return true;
        if (n % 2 == 0 || n % 3 == 0) return false;

        for (int i = 5; i * i <= n; i += 6)
        {
            if (n % i == 0 || n % (i + 2) == 0)
                return false;
        }
        return true;
    }
}
