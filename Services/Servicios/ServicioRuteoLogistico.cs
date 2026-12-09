using System.Text;
using LogisticaRuteo.DataStructures.Grafos;
using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Exceptions;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Servicio encargado de gestionar la red logística ponderada, ejecutar el algoritmo de Dijkstra
/// utilizando nuestra propia <see cref="ColaPrioridadHeap{T}"/> y reconstruir recursivamente la hoja de ruta.
/// </summary>
public sealed class ServicioRuteoLogistico
{
    private readonly GrafoPonderado _grafo;

    /// <summary>
    /// Estructura auxiliar privada para encolar pares (índice de nodo, distancia acumulada) en Dijkstra.
    /// </summary>
    private readonly struct EstadoNodoDijkstra
    {
        public int IndiceNodo { get; }
        public double Distancia { get; }

        public EstadoNodoDijkstra(int indiceNodo, double distancia)
        {
            IndiceNodo = indiceNodo;
            Distancia = distancia;
        }
    }

    /// <summary>
    /// Inicializa el servicio sobre una instancia de grafo ponderado propio.
    /// </summary>
    public ServicioRuteoLogistico(GrafoPonderado? grafo = null)
    {
        _grafo = grafo ?? new GrafoPonderado();
    }

    /// <summary>
    /// Exposición de lectura del grafo subyacente para consultas y visualización GDI+.
    /// </summary>
    public GrafoPonderado Grafo => _grafo;

    /// <summary>
    /// Agrega un nodo de distribución a la red logística.
    /// </summary>
    public void AgregarNodo(NodoDistribucion nodo) => _grafo.AgregarNodo(nodo);

    /// <summary>
    /// Agrega un tramo vial ponderado entre dos nodos existentes.
    /// </summary>
    public void AgregarArista(AristaVial arista) => _grafo.AgregarArista(arista);

    /// <summary>
    /// Elimina un nodo y sus conexiones asociadas en cascada (sin validar paquetes; usar <see cref="ServicioEdicionRed"/>).
    /// </summary>
    public bool EliminarNodo(string nodoId) => _grafo.EliminarNodo(nodoId);

    /// <summary>
    /// Elimina una arista (y su inversa si es bidireccional).
    /// </summary>
    public bool EliminarArista(string origenId, string destinoId, bool bidireccional = true) =>
        _grafo.EliminarArista(origenId, destinoId, bidireccional);

    /// <summary>
    /// Obtiene un nodo por identificador o <c>null</c> si no existe.
    /// </summary>
    public NodoDistribucion? ObtenerNodo(string nodoId) => _grafo.ObtenerNodo(nodoId);

    /// <summary>
    /// Reposiciona un nodo existente en el lienzo. Las coordenadas se normalizan al rango visible (0.04–0.96 / 0.05–0.92).
    /// </summary>
    public void MoverNodo(string nodoId, float posX, float posY)
    {
        NodoDistribucion nodo = _grafo.ObtenerNodo(nodoId)
            ?? throw new ElementoNoEncontradoException(nodoId, $"El nodo '{nodoId}' no existe en la red.");
        nodo.PosX = Math.Clamp(posX, 0.04f, 0.96f);
        nodo.PosY = Math.Clamp(posY, 0.05f, 0.92f);
    }

    /// <summary>
    /// Calcula la ruta óptima mediante Dijkstra desde cero con <see cref="ColaPrioridadHeap{T}"/>,
    /// registrando la traza paso a paso y reconstruyendo el camino mínimo de manera puramente recursiva.
    /// Maneja grafos no conexos retornando <c>ExisteRuta = false</c> de forma controlada.
    /// </summary>
    public RutaEntrega CalcularRutaOptima(string origenId, string destinoId)
    {
        if (string.IsNullOrWhiteSpace(origenId))
            throw new ArgumentException("El nodo origen es obligatorio.", nameof(origenId));
        if (string.IsNullOrWhiteSpace(destinoId))
            throw new ArgumentException("El nodo destino es obligatorio.", nameof(destinoId));

        string idOrig = origenId.Trim().ToUpperInvariant();
        string idDest = destinoId.Trim().ToUpperInvariant();

        if (!_grafo.IntentarObtenerIndiceNodo(idOrig, out int idxOrigen))
            throw new ElementoNoEncontradoException(idOrig, $"El nodo origen '{idOrig}' no existe en la red.");
        if (!_grafo.IntentarObtenerIndiceNodo(idDest, out int idxDestino))
            throw new ElementoNoEncontradoException(idDest, $"El nodo destino '{idDest}' no existe en la red.");

        int n = _grafo.CantidadNodos;
        var distancias = new double[n];
        var predecesores = new int[n];
        var aristaHacia = new AristaVial?[n];
        var visitados = new bool[n];

        for (int i = 0; i < n; i++)
        {
            distancias[i] = double.PositiveInfinity;
            predecesores[i] = -1;
        }
        distancias[idxOrigen] = 0.0;

        var colaMinima = new ColaPrioridadHeap<EstadoNodoDijkstra>(
            (a, b) => a.Distancia.CompareTo(b.Distancia),
            Math.Max(16, n * 2),
            Math.Max(1024, n * n + 16));

        colaMinima.Encolar(new EstadoNodoDijkstra(idxOrigen, 0.0));

        var pasosTraza = new ArregloDinamicoPropio<PasoDijkstra>(n);
        int iteracion = 1;

        while (!colaMinima.EstaVacia)
        {
            EstadoNodoDijkstra actual = colaMinima.Desencolar();
            int u = actual.IndiceNodo;

            if (visitados[u])
                continue;

            visitados[u] = true;
            NodoDistribucion nodoU = _grafo.ObtenerNodoPorIndice(u);

            // Relajación de todas las aristas salientes en la lista de adyacencia de u
            ListaEnlazadaPropia<AristaVial> adyacentes = _grafo.ObtenerListaAdyacenciaPorIndice(u);
            NodoLista<AristaVial>? cursor = adyacentes.Cabeza;
            while (cursor is not null)
            {
                AristaVial arista = cursor.Valor;
                if (_grafo.IntentarObtenerIndiceNodo(arista.DestinoId, out int v) && !visitados[v])
                {
                    double nuevaDistancia = distancias[u] + arista.DistanciaKm;
                    if (nuevaDistancia < distancias[v])
                    {
                        distancias[v] = nuevaDistancia;
                        predecesores[v] = u;
                        aristaHacia[v] = arista;
                        colaMinima.Encolar(new EstadoNodoDijkstra(v, nuevaDistancia));
                    }
                }
                cursor = cursor.Siguiente;
            }

            pasosTraza.Agregar(new PasoDijkstra(
                iteracion++,
                nodoU.Id,
                nodoU.Nombre,
                Math.Round(distancias[u], 2),
                ConstruirResumenVisitados(visitados, n),
                ConstruirResumenDistancias(distancias, n)));

            if (u == idxDestino)
                break;
        }

        // Manejo controlado de grafo no conexo o destino inalcanzable
        if (double.IsPositiveInfinity(distancias[idxDestino]))
        {
            string msgNoConexo = $"Grafo no conexo: no existe ruta posible desde '{idOrig}' hasta '{idDest}'. " +
                                 "El nodo destino pertenece a una componente desconectada o sin aristas entrantes.";
            return new RutaEntrega(
                idOrig,
                idDest,
                existeRuta: false,
                distanciaTotalKm: double.PositiveInfinity,
                tiempoTotalMin: 0,
                costoTotalMxn: 0,
                secuenciaNodos: [],
                secuenciaAristas: [],
                pasosDijkstra: pasosTraza.ObtenerCopiaArreglo(),
                hojaDeRutaTexto: msgNoConexo,
                mensaje: msgNoConexo);
        }

        // Reconstrucción puramente recursiva del camino mínimo
        var secuenciaNodosDinamica = new ArregloDinamicoPropio<NodoDistribucion>(n);
        var secuenciaAristasDinamica = new ArregloDinamicoPropio<AristaVial>(n);
        ReconstruirCaminoRecursivo(
            idxOrigen,
            idxDestino,
            predecesores,
            aristaHacia,
            secuenciaNodosDinamica,
            secuenciaAristasDinamica);

        NodoDistribucion[] secuenciaNodos = secuenciaNodosDinamica.ObtenerCopiaArreglo();
        AristaVial[] secuenciaAristas = secuenciaAristasDinamica.ObtenerCopiaArreglo();

        double tiempoTotal = 0;
        double costoTotal = 0;
        for (int i = 0; i < secuenciaAristas.Length; i++)
        {
            tiempoTotal += secuenciaAristas[i].TiempoEstimadoMin;
            costoTotal += secuenciaAristas[i].CostoOperativo;
        }

        double distanciaFinal = Math.Round(distancias[idxDestino], 2);
        string hojaRuta = GenerarHojaDeRuta(secuenciaNodos, secuenciaAristas, distanciaFinal, tiempoTotal, costoTotal);

        return new RutaEntrega(
            idOrig,
            idDest,
            existeRuta: true,
            distanciaTotalKm: distanciaFinal,
            tiempoTotalMin: Math.Round(tiempoTotal, 1),
            costoTotalMxn: Math.Round(costoTotal, 2),
            secuenciaNodos: secuenciaNodos,
            secuenciaAristas: secuenciaAristas,
            pasosDijkstra: pasosTraza.ObtenerCopiaArreglo(),
            hojaDeRutaTexto: hojaRuta,
            mensaje: $"Ruta óptima calculada: {distanciaFinal:F2} km en {secuenciaNodos.Length} paradas.");
    }

    /// <summary>
    /// Función recursiva pura que remonta el arreglo de predecesores desde el destino hasta el origen
    /// para construir la secuencia exacta de nodos y aristas en orden directo (Origen -> Destino).
    /// </summary>
    private void ReconstruirCaminoRecursivo(
        int indiceOrigen,
        int indiceActual,
        int[] predecesores,
        AristaVial?[] aristaHacia,
        ArregloDinamicoPropio<NodoDistribucion> nodosRuta,
        ArregloDinamicoPropio<AristaVial> aristasRuta)
    {
        if (indiceActual == indiceOrigen)
        {
            nodosRuta.Agregar(_grafo.ObtenerNodoPorIndice(indiceActual));
            return;
        }

        int anterior = predecesores[indiceActual];
        if (anterior == -1)
            return;

        ReconstruirCaminoRecursivo(indiceOrigen, anterior, predecesores, aristaHacia, nodosRuta, aristasRuta);

        if (aristaHacia[indiceActual] is not null)
            aristasRuta.Agregar(aristaHacia[indiceActual]!);

        nodosRuta.Agregar(_grafo.ObtenerNodoPorIndice(indiceActual));
    }

    private string ConstruirResumenVisitados(bool[] visitados, int n)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < n; i++)
        {
            if (visitados[i])
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(_grafo.ObtenerNodoPorIndice(i).Id);
            }
        }
        return sb.ToString();
    }

    private string ConstruirResumenDistancias(double[] distancias, int n)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < n; i++)
        {
            if (i > 0) sb.Append(" | ");
            string id = _grafo.ObtenerNodoPorIndice(i).Id;
            string dist = double.IsPositiveInfinity(distancias[i]) ? "∞" : $"{distancias[i]:F1}";
            sb.Append(id).Append(':').Append(dist);
        }
        return sb.ToString();
    }

    private static string GenerarHojaDeRuta(
        NodoDistribucion[] nodos,
        AristaVial[] aristas,
        double distanciaTotalKm,
        double tiempoTotalMin,
        double costoTotalMxn)
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== HOJA DE RUTA DEL TRANSPORTISTA ===");
        sb.AppendLine($"Origen : {nodos[0].Id} - {nodos[0].Nombre} [{nodos[0].Tipo}]");
        sb.AppendLine($"Destino: {nodos[^1].Id} - {nodos[^1].Nombre} [{nodos[^1].Tipo}]");
        sb.AppendLine("--------------------------------------");

        if (aristas.Length == 0)
        {
            sb.AppendLine("El origen y el destino coinciden (0.00 km).");
        }
        else
        {
            double acumulado = 0;
            for (int i = 0; i < aristas.Length; i++)
            {
                AristaVial tramo = aristas[i];
                acumulado += tramo.DistanciaKm;
                sb.AppendLine(
                    $"Tramo {i + 1}: {nodos[i].Nombre} ({tramo.OrigenId}) -> {nodos[i + 1].Nombre} ({tramo.DestinoId}) | " +
                    $"{tramo.DistanciaKm:F1} km | {tramo.TiempoEstimadoMin:F0} min | Acum: {acumulado:F1} km");
            }
        }

        sb.AppendLine("--------------------------------------");
        sb.AppendLine($"TOTAL DISTANCIA : {distanciaTotalKm:F2} km");
        sb.AppendLine($"TIEMPO ESTIMADO : {tiempoTotalMin:F1} min");
        sb.AppendLine($"COSTO OPERATIVO : ${costoTotalMxn:F2} MXN");
        return sb.ToString();
    }
}
