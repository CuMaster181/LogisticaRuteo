using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.DataStructures.NoLineales;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.Grafos;

/// <summary>
/// Grafo ponderado implementado desde cero mediante Listas de Adyacencia propias
/// (<see cref="ListaEnlazadaPropia{T}"/>) e indexación de vértices con <see cref="TablaHash{TKey, TValue}"/> propia.
/// Soporta creación y eliminación libre de vértices y aristas, así como exportación a Matriz de Adyacencia.
/// </summary>
public sealed class GrafoPonderado : IGrafoPonderado
{
    private readonly ArregloDinamicoPropio<NodoDistribucion> _nodos;
    private readonly ArregloDinamicoPropio<ListaEnlazadaPropia<AristaVial>> _listasAdyacencia;
    private readonly TablaHash<string, int> _indicePorId;

    /// <inheritdoc />
    public int CantidadNodos => _nodos.Cantidad;

    /// <inheritdoc />
    public int CantidadAristas
    {
        get
        {
            int total = 0;
            for (int i = 0; i < _listasAdyacencia.Cantidad; i++)
                total += _listasAdyacencia[i].Cantidad;
            return total;
        }
    }

    /// <summary>
    /// Inicializa un grafo ponderado vacío.
    /// </summary>
    public GrafoPonderado()
    {
        _nodos = new ArregloDinamicoPropio<NodoDistribucion>(16);
        _listasAdyacencia = new ArregloDinamicoPropio<ListaEnlazadaPropia<AristaVial>>(16);
        _indicePorId = new TablaHash<string, int>(31);
    }

    /// <inheritdoc />
    public void AgregarNodo(NodoDistribucion nodo)
    {
        ArgumentNullException.ThrowIfNull(nodo);
        if (_indicePorId.ContieneClave(nodo.Id))
            throw new ElementoDuplicadoException(nodo.Id, $"Ya existe un nodo con el identificador '{nodo.Id}'.");

        int indice = _nodos.Cantidad;
        _nodos.Agregar(nodo);
        _listasAdyacencia.Agregar(new ListaEnlazadaPropia<AristaVial>());
        _indicePorId.Insertar(nodo.Id, indice);
    }

    /// <inheritdoc />
    public void AgregarArista(AristaVial arista)
    {
        ArgumentNullException.ThrowIfNull(arista);

        if (!_indicePorId.IntentarBuscar(arista.OrigenId, out int indiceOrigen, out _))
            throw new ElementoNoEncontradoException(arista.OrigenId, $"El nodo origen '{arista.OrigenId}' no existe en el grafo.");

        if (!_indicePorId.IntentarBuscar(arista.DestinoId, out int indiceDestino, out _))
            throw new ElementoNoEncontradoException(arista.DestinoId, $"El nodo destino '{arista.DestinoId}' no existe en el grafo.");

        if (string.Equals(arista.OrigenId, arista.DestinoId, StringComparison.OrdinalIgnoreCase))
            throw new LogisticaException("No se permiten auto-lazos en la red vial logística.");

        InsertarOActualizarArista(_listasAdyacencia[indiceOrigen], arista);

        if (arista.Bidireccional)
        {
            var inversa = new AristaVial(
                arista.DestinoId,
                arista.OrigenId,
                arista.DistanciaKm,
                arista.TiempoEstimadoMin,
                arista.CostoOperativo,
                bidireccional: true);
            InsertarOActualizarArista(_listasAdyacencia[indiceDestino], inversa);
        }
    }

    /// <inheritdoc />
    public bool EliminarNodo(string nodoId)
    {
        if (string.IsNullOrWhiteSpace(nodoId))
            return false;

        string clave = nodoId.Trim().ToUpperInvariant();
        if (!_indicePorId.IntentarBuscar(clave, out int indiceEliminar, out _))
            return false;

        _nodos.RemoverEn(indiceEliminar);
        _listasAdyacencia.RemoverEn(indiceEliminar);

        // Eliminación en cascada de todas las aristas entrantes hacia el nodo eliminado
        for (int i = 0; i < _listasAdyacencia.Cantidad; i++)
        {
            while (_listasAdyacencia[i].EliminarPrimeroQue(a => string.Equals(a.DestinoId, clave, StringComparison.OrdinalIgnoreCase)))
            {
            }
        }

        // Reindexar tabla hash
        _indicePorId.Limpiar();
        for (int i = 0; i < _nodos.Cantidad; i++)
            _indicePorId.Insertar(_nodos[i].Id, i);

        return true;
    }

    /// <inheritdoc />
    public bool EliminarArista(string origenId, string destinoId, bool bidireccional = true)
    {
        if (string.IsNullOrWhiteSpace(origenId) || string.IsNullOrWhiteSpace(destinoId))
            return false;

        string u = origenId.Trim().ToUpperInvariant();
        string v = destinoId.Trim().ToUpperInvariant();
        bool eliminada = false;

        if (_indicePorId.IntentarBuscar(u, out int idxU, out _))
            eliminada |= _listasAdyacencia[idxU].EliminarPrimeroQue(a => string.Equals(a.DestinoId, v, StringComparison.OrdinalIgnoreCase));

        if (bidireccional && _indicePorId.IntentarBuscar(v, out int idxV, out _))
            eliminada |= _listasAdyacencia[idxV].EliminarPrimeroQue(a => string.Equals(a.DestinoId, u, StringComparison.OrdinalIgnoreCase));

        return eliminada;
    }

    /// <inheritdoc />
    public NodoDistribucion? ObtenerNodo(string nodoId)
    {
        if (string.IsNullOrWhiteSpace(nodoId))
            return null;

        string clave = nodoId.Trim().ToUpperInvariant();
        if (_indicePorId.IntentarBuscar(clave, out int indice, out _))
            return _nodos[indice];
        return null;
    }

    /// <summary>
    /// Obtiene el índice interno de un nodo en tiempo O(1) promedio.
    /// </summary>
    public bool IntentarObtenerIndiceNodo(string nodoId, out int indice)
    {
        indice = -1;
        if (string.IsNullOrWhiteSpace(nodoId))
            return false;
        return _indicePorId.IntentarBuscar(nodoId.Trim().ToUpperInvariant(), out indice, out _);
    }

    /// <summary>
    /// Obtiene un nodo directamente por su índice interno.
    /// </summary>
    public NodoDistribucion ObtenerNodoPorIndice(int indice) => _nodos[indice];

    /// <summary>
    /// Obtiene la lista enlazada de adyacencia por índice interno.
    /// </summary>
    public ListaEnlazadaPropia<AristaVial> ObtenerListaAdyacenciaPorIndice(int indice) => _listasAdyacencia[indice];

    /// <inheritdoc />
    public NodoDistribucion[] ObtenerNodos() => _nodos.ObtenerCopiaArreglo();

    /// <inheritdoc />
    public AristaVial[] ObtenerAdyacentes(string nodoId)
    {
        if (string.IsNullOrWhiteSpace(nodoId))
            return [];

        string clave = nodoId.Trim().ToUpperInvariant();
        if (!_indicePorId.IntentarBuscar(clave, out int indice, out _))
            return [];

        return _listasAdyacencia[indice].ObtenerTodos();
    }

    /// <inheritdoc />
    public AristaVial[] ObtenerTodasLasAristas()
    {
        var resultado = new AristaVial[CantidadAristas];
        int pos = 0;
        for (int i = 0; i < _listasAdyacencia.Cantidad; i++)
        {
            NodoLista<AristaVial>? actual = _listasAdyacencia[i].Cabeza;
            while (actual is not null)
            {
                resultado[pos++] = actual.Valor;
                actual = actual.Siguiente;
            }
        }
        return resultado;
    }

    /// <inheritdoc />
    public double[,] ObtenerMatrizAdyacencia(out string[] encabezadosNodos)
    {
        int n = _nodos.Cantidad;
        encabezadosNodos = new string[n];
        var matriz = new double[n, n];

        for (int i = 0; i < n; i++)
        {
            encabezadosNodos[i] = _nodos[i].Id;
            for (int j = 0; j < n; j++)
                matriz[i, j] = i == j ? 0.0 : double.PositiveInfinity;
        }

        for (int i = 0; i < n; i++)
        {
            NodoLista<AristaVial>? actual = _listasAdyacencia[i].Cabeza;
            while (actual is not null)
            {
                if (_indicePorId.IntentarBuscar(actual.Valor.DestinoId, out int j, out _))
                {
                    if (actual.Valor.DistanciaKm < matriz[i, j])
                        matriz[i, j] = actual.Valor.DistanciaKm;
                }
                actual = actual.Siguiente;
            }
        }

        return matriz;
    }

    private static void InsertarOActualizarArista(ListaEnlazadaPropia<AristaVial> lista, AristaVial arista)
    {
        lista.EliminarPrimeroQue(a => string.Equals(a.DestinoId, arista.DestinoId, StringComparison.OrdinalIgnoreCase));
        lista.AgregarAlFinal(arista);
    }
}
