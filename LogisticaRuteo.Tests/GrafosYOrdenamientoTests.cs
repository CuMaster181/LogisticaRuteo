using LogisticaRuteo.DataStructures.Grafos;
using LogisticaRuteo.DataStructures.Ordenamiento;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Services.Comparadores;
using LogisticaRuteo.Services.Servicios;

namespace LogisticaRuteo.Tests;

public class GrafosYOrdenamientoTests
{
    [Fact]
    public void Dijkstra_CalculaRutaOptimaYReconstruyeRecursivamente()
    {
        var grafo = new GrafoPonderado();
        grafo.AgregarNodo(new NodoDistribucion("A", "Almacén A", TipoNodo.AlmacenCentral, 0.1f, 0.5f));
        grafo.AgregarNodo(new NodoDistribucion("B", "Centro B", TipoNodo.CentroAcopio, 0.4f, 0.2f));
        grafo.AgregarNodo(new NodoDistribucion("C", "Centro C", TipoNodo.CentroAcopio, 0.4f, 0.8f));
        grafo.AgregarNodo(new NodoDistribucion("D", "Domicilio D", TipoNodo.DomicilioEntrega, 0.8f, 0.5f));

        // Ruta directa A->B->D = 10 + 15 = 25 km
        // Ruta más corta A->C->B->D = 4 + 3 + 15 = 22 km
        grafo.AgregarArista(new AristaVial("A", "B", 10));
        grafo.AgregarArista(new AristaVial("A", "C", 4));
        grafo.AgregarArista(new AristaVial("C", "B", 3));
        grafo.AgregarArista(new AristaVial("B", "D", 15));
        grafo.AgregarArista(new AristaVial("C", "D", 30));

        var servicio = new ServicioRuteoLogistico(grafo);
        RutaEntrega ruta = servicio.CalcularRutaOptima("A", "D");

        Assert.True(ruta.ExisteRuta);
        Assert.Equal(22.0, ruta.DistanciaTotalKm);
        Assert.Equal(["A", "C", "B", "D"], ruta.SecuenciaNodos.Select(n => n.Id).ToArray());
        Assert.NotEmpty(ruta.PasosDijkstra);
        Assert.Contains("HOJA DE RUTA", ruta.HojaDeRutaTexto);
    }

    [Fact]
    public void Dijkstra_GrafoNoConexo_RetornaRutaInexistenteSinColapsar()
    {
        var grafo = new GrafoPonderado();
        grafo.AgregarNodo(new NodoDistribucion("N1", "Almacén", TipoNodo.AlmacenCentral, 0.1f, 0.1f));
        grafo.AgregarNodo(new NodoDistribucion("N2", "Centro", TipoNodo.CentroAcopio, 0.3f, 0.3f));
        grafo.AgregarNodo(new NodoDistribucion("ISLA", "Domicilio Desconectado", TipoNodo.DomicilioEntrega, 0.9f, 0.9f));
        grafo.AgregarArista(new AristaVial("N1", "N2", 50));

        var servicio = new ServicioRuteoLogistico(grafo);
        RutaEntrega ruta = servicio.CalcularRutaOptima("N1", "ISLA");

        Assert.False(ruta.ExisteRuta);
        Assert.True(double.IsPositiveInfinity(ruta.DistanciaTotalKm));
        Assert.Empty(ruta.SecuenciaNodos);
        Assert.Contains("no conexo", ruta.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void QuickSortYMergeSort_CasosDeBordeY100MilElementos()
    {
        var quick = new QuickSortOrdenador<int>();
        var merge = new MergeSortOrdenador<int>();

        // Arreglo vacío
        int[] vacio = [];
        Assert.Equal(0, quick.Ordenar(vacio, (a, b) => a.CompareTo(b)));
        Assert.Equal(0, merge.Ordenar(vacio, (a, b) => a.CompareTo(b)));

        // Un solo elemento
        int[] uno = [42];
        quick.Ordenar(uno, (a, b) => a.CompareTo(b));
        Assert.Equal([42], uno);

        // Elementos repetidos en orden inverso
        int[] repetidos = [9, 5, 5, 3, 9, 1, 3, 1];
        quick.Ordenar(repetidos, (a, b) => a.CompareTo(b));
        Assert.Equal([1, 1, 3, 3, 5, 5, 9, 9], repetidos);

        // 100,000 paquetes aleatorios ordenados por Peso
        var quickPaquetes = new QuickSortOrdenador<Paquete>();
        Paquete[] lote100k = GeneradorDatosAleatorios.GenerarLotePaquetes(100_000, semilla: 99);
        Comparison<Paquete> cmpPeso = ComparadoresPaquetes.ObtenerComparadorOrdenamiento(CriterioOrdenamiento.Peso);

        long comparaciones = quickPaquetes.Ordenar(lote100k, cmpPeso);
        Assert.True(comparaciones > 0);
        for (int i = 1; i < lote100k.Length; i++)
            Assert.True(cmpPeso(lote100k[i - 1], lote100k[i]) <= 0);
    }

    [Fact]
    public void GrafoPonderado_MatrizAdyacenciaYEliminacionDeNodo()
    {
        var grafo = new GrafoPonderado();
        grafo.AgregarNodo(new NodoDistribucion("N1", "Nodo 1", TipoNodo.AlmacenCentral, 0.1f, 0.1f));
        grafo.AgregarNodo(new NodoDistribucion("N2", "Nodo 2", TipoNodo.CentroAcopio, 0.5f, 0.5f));
        grafo.AgregarNodo(new NodoDistribucion("N3", "Nodo 3", TipoNodo.DomicilioEntrega, 0.9f, 0.9f));
        grafo.AgregarArista(new AristaVial("N1", "N2", 12.0));
        grafo.AgregarArista(new AristaVial("N2", "N3", 18.0));

        double[,] matriz = grafo.ObtenerMatrizAdyacencia(out string[] headers);
        Assert.Equal(["N1", "N2", "N3"], headers);
        Assert.Equal(0.0, matriz[0, 0]);
        Assert.Equal(12.0, matriz[0, 1]);
        Assert.True(double.IsPositiveInfinity(matriz[0, 2]));

        Assert.True(grafo.EliminarNodo("N2"));
        Assert.Equal(2, grafo.CantidadNodos);
        Assert.Empty(grafo.ObtenerAdyacentes("N1"));
    }

    [Fact]
    public async Task BenchmarkService_EjecutaBateria10k50k100kCorrectamente()
    {
        var benchmark = new BenchmarkService();
        var (ordenamientos, busquedas) = await benchmark.EjecutarBateriaCompletaAsync(CriterioOrdenamiento.Peso);

        Assert.Equal(9, ordenamientos.Length); // 3 tamaños * 3 algoritmos
        Assert.Equal(3, busquedas.Length);     // 10k, 50k, 100k
        Assert.All(ordenamientos, r => Assert.True(r.VerificadoOrdenado));
    }
}
