using LogisticaRuteo.Domain.Entities;

namespace LogisticaRuteo.Domain.Interfaces;

/// <summary>
/// Contrato TDA para el buffer lineal de recepción de paquetes o pedidos con control explícito de capacidad.
/// </summary>
public interface IBufferRecepcion<T>
{
    /// <summary>
    /// Cantidad actual de elementos en el buffer.
    /// </summary>
    int Cantidad { get; }

    /// <summary>
    /// Capacidad asignada en el arreglo subyacente.
    /// </summary>
    int Capacidad { get; }

    /// <summary>
    /// Memoria estimada consumida por el buffer en bytes.
    /// </summary>
    long MemoriaEstimadaBytes { get; }

    /// <summary>
    /// Agrega un elemento al final del buffer, redimensionando si es necesario.
    /// </summary>
    void Agregar(T elemento);

    /// <summary>
    /// Extrae y retorna el primer elemento en orden FIFO de recepción.
    /// </summary>
    T ExtraerPrimero();

    /// <summary>
    /// Elimina un elemento específico en el índice indicado.
    /// </summary>
    T RemoverEn(int indice);

    /// <summary>
    /// Obtiene el elemento ubicado en un índice sin extraerlo.
    /// </summary>
    T ObtenerEn(int indice);

    /// <summary>
    /// Devuelve una copia en arreglo con todos los elementos actuales.
    /// </summary>
    T[] ObtenerTodos();

    /// <summary>
    /// Vacía el buffer liberando referencias.
    /// </summary>
    void Limpiar();
}

/// <summary>
/// Contrato TDA para la cola de prioridad basada en montículo binario (Binary Heap).
/// </summary>
public interface IColaPrioridad<T>
{
    /// <summary>
    /// Número de elementos actualmente encolados.
    /// </summary>
    int Cantidad { get; }

    /// <summary>
    /// Capacidad actual reservada en el arreglo del montículo.
    /// </summary>
    int Capacidad { get; }

    /// <summary>
    /// Indica si la cola carece de elementos.
    /// </summary>
    bool EstaVacia { get; }

    /// <summary>
    /// Inserta un elemento reequilibrando el montículo hacia arriba (SiftUp).
    /// </summary>
    void Encolar(T elemento);

    /// <summary>
    /// Extrae el elemento de máxima prioridad reequilibrando el montículo hacia abajo (SiftDown).
    /// </summary>
    T Desencolar();

    /// <summary>
    /// Consulta el elemento en la cima sin extraerlo.
    /// </summary>
    T Cima();

    /// <summary>
    /// Retorna un arreglo con los elementos ordenados por prioridad sin alterar la cola.
    /// </summary>
    T[] ObtenerVistaOrdenada();

    /// <summary>
    /// Limpia la cola de prioridad.
    /// </summary>
    void Limpiar();
}

/// <summary>
/// Contrato TDA para la pila LIFO de auditoría transaccional y reversión de estados.
/// </summary>
public interface IPila<T>
{
    /// <summary>
    /// Cantidad de elementos actualmente apilados.
    /// </summary>
    int Cantidad { get; }

    /// <summary>
    /// Capacidad máxima configurada para prevenir desbordamientos.
    /// </summary>
    int CapacidadMaxima { get; }

    /// <summary>
    /// Indica si la pila está vacía.
    /// </summary>
    bool EstaVacia { get; }

    /// <summary>
    /// Inserta un elemento en el tope de la pila.
    /// </summary>
    void Apilar(T elemento);

    /// <summary>
    /// Extrae y retorna el elemento ubicado en el tope de la pila.
    /// </summary>
    T Desapilar();

    /// <summary>
    /// Consulta el elemento del tope sin extraerlo.
    /// </summary>
    T Cima();

    /// <summary>
    /// Devuelve los elementos desde el tope hasta la base sin modificar la pila.
    /// </summary>
    T[] ObtenerElementos();

    /// <summary>
    /// Vacía la pila.
    /// </summary>
    void Limpiar();
}

/// <summary>
/// Contrato TDA para estructuras no lineales de indexación y búsqueda por clave.
/// </summary>
public interface IIndiceBusqueda<TKey, TValue> where TKey : IComparable<TKey>
{
    /// <summary>
    /// Total de elementos indexados.
    /// </summary>
    int Cantidad { get; }

    /// <summary>
    /// Inserta o actualiza una clave con su valor asociado.
    /// </summary>
    void Insertar(TKey clave, TValue valor);

    /// <summary>
    /// Busca una clave e informa si existe junto con el valor y número de comparaciones.
    /// </summary>
    bool IntentarBuscar(TKey clave, out TValue? valor, out int comparaciones);

    /// <summary>
    /// Elimina una clave del índice retornando verdadero si existía.
    /// </summary>
    bool Eliminar(TKey clave);

    /// <summary>
    /// Verifica si la clave existe en el índice.
    /// </summary>
    bool ContieneClave(TKey clave);

    /// <summary>
    /// Elimina todos los elementos del índice.
    /// </summary>
    void Limpiar();
}

/// <summary>
/// Contrato TDA para el grafo ponderado de la red de distribución logística.
/// </summary>
public interface IGrafoPonderado
{
    /// <summary>
    /// Cantidad total de vértices registrados en el grafo.
    /// </summary>
    int CantidadNodos { get; }

    /// <summary>
    /// Cantidad total de aristas dirigidas registradas en las listas de adyacencia.
    /// </summary>
    int CantidadAristas { get; }

    /// <summary>
    /// Agrega un nuevo vértice a la red logística.
    /// </summary>
    void AgregarNodo(NodoDistribucion nodo);

    /// <summary>
    /// Agrega una arista ponderada entre dos nodos existentes.
    /// </summary>
    void AgregarArista(AristaVial arista);

    /// <summary>
    /// Elimina un nodo y todas sus aristas incidentes en cascada.
    /// </summary>
    bool EliminarNodo(string nodoId);

    /// <summary>
    /// Elimina una arista entre origen y destino (opcionalmente en ambos sentidos si es bidireccional).
    /// </summary>
    bool EliminarArista(string origenId, string destinoId, bool bidireccional = true);

    /// <summary>
    /// Obtiene un nodo por su identificador.
    /// </summary>
    NodoDistribucion? ObtenerNodo(string nodoId);

    /// <summary>
    /// Obtiene la lista completa de nodos registrados.
    /// </summary>
    NodoDistribucion[] ObtenerNodos();

    /// <summary>
    /// Obtiene todas las aristas salientes de un nodo desde su lista de adyacencia.
    /// </summary>
    AristaVial[] ObtenerAdyacentes(string nodoId);

    /// <summary>
    /// Obtiene todas las aristas del grafo.
    /// </summary>
    AristaVial[] ObtenerTodasLasAristas();

    /// <summary>
    /// Exporta la matriz de adyacencia ponderada (Infinito positivo donde no hay conexión).
    /// </summary>
    double[,] ObtenerMatrizAdyacencia(out string[] encabezadosNodos);
}

/// <summary>
/// Contrato TDA para algoritmos propios de ordenamiento interno.
/// </summary>
public interface IOrdenador<T>
{
    /// <summary>
    /// Nombre identificativo del algoritmo de ordenamiento.
    /// </summary>
    string NombreAlgoritmo { get; }

    /// <summary>
    /// Complejidad temporal asintótica teórica.
    /// </summary>
    string ComplejidadTeorica { get; }

    /// <summary>
    /// Ordena un arreglo in-place utilizando el comparador especificado y retorna el total de comparaciones.
    /// </summary>
    long Ordenar(T[] arreglo, Comparison<T> comparador);
}
