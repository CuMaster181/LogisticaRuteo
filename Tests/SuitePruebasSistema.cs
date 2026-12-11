using System.Diagnostics;
using LogisticaRuteo.DataStructures.Busqueda;
using LogisticaRuteo.DataStructures.Grafos;
using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.DataStructures.NoLineales;
using LogisticaRuteo.DataStructures.Ordenamiento;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Services.Comparadores;
using LogisticaRuteo.Services.Servicios;

namespace LogisticaRuteo.Tests;

/// <summary>
/// Caso de prueba ejecutable dentro de la aplicación.
/// </summary>
public sealed class CasoPrueba
{
    /// <summary>
    /// Identificador corto del caso (p. ej. L01).
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Categoría funcional del caso.
    /// </summary>
    public string Categoria { get; }

    /// <summary>
    /// Descripción breve de lo que verifica.
    /// </summary>
    public string Nombre { get; }

    /// <summary>
    /// Cuerpo de la prueba; lanza <see cref="AfirmacionFallidaException"/> u otra excepción si falla.
    /// </summary>
    public Action Ejecutar { get; }

    /// <summary>
    /// Crea un caso de prueba.
    /// </summary>
    public CasoPrueba(string id, string categoria, string nombre, Action ejecutar)
    {
        Id = id;
        Categoria = categoria;
        Nombre = nombre;
        Ejecutar = ejecutar;
    }
}

/// <summary>
/// Suite integrada de pruebas unitarias, de borde e integración del sistema.
/// Cada caso crea su propio escenario para ser independiente del orden de ejecución.
/// </summary>
public static class SuitePruebasSistema
{
    /// <summary>
    /// Ejecuta todos los casos de forma real (cada uno con <see cref="System.Diagnostics.Stopwatch"/>).
    /// Informa al iniciar cada caso ("Ejecutando...") y al terminar (APROBADA / FALLIDA con tiempo y mensaje).
    /// Un caso que falla o lanza una excepción no detiene la suite.
    /// </summary>
    /// <param name="progreso">Canal de progreso en tiempo real para la interfaz (puede ser nulo).</param>
    /// <param name="ct">Token de cancelación; se revisa entre casos.</param>
    public static ResultadoPrueba[] EjecutarTodas(IProgress<ProgresoPrueba>? progreso = null, CancellationToken ct = default)
    {
        CasoPrueba[] casos = ObtenerCasos();
        var resultados = new ArregloDinamicoPropio<ResultadoPrueba>(casos.Length);

        for (int i = 0; i < casos.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            CasoPrueba caso = casos[i];
            progreso?.Report(new ProgresoPrueba { Indice = i, Id = caso.Id, Estado = EstadoEjecucion.Ejecutando });

            var sw = Stopwatch.StartNew();
            bool aprobada;
            string mensaje;
            try
            {
                caso.Ejecutar();
                aprobada = true;
                mensaje = "Cumple lo esperado.";
            }
            catch (Exception ex)
            {
                aprobada = false;
                mensaje = ex is AfirmacionFallidaException
                    ? ex.Message
                    : $"Excepción inesperada: {ex.GetType().FullName}: {ex.Message}";
            }
            sw.Stop();

            ResultadoPrueba resultado = new ResultadoPrueba
            {
                Id = caso.Id,
                Categoria = caso.Categoria,
                Nombre = caso.Nombre,
                Aprobada = aprobada,
                TiempoMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3),
                Mensaje = mensaje
            };
            resultados.Agregar(resultado);

            progreso?.Report(new ProgresoPrueba
            {
                Indice = i,
                Id = caso.Id,
                Estado = aprobada ? EstadoEjecucion.Aprobada : EstadoEjecucion.Fallida,
                Resultado = resultado
            });
        }

        return resultados.ObtenerCopiaArreglo();
    }

    /// <summary>
    /// Catálogo completo de casos de prueba del sistema.
    /// </summary>
    public static CasoPrueba[] ObtenerCasos()
    {
        var casos = new ArregloDinamicoPropio<CasoPrueba>(48);

        // ===== Estructuras lineales =====
        casos.Agregar(new("L01", "Lineales", "Pila vacía lanza EstructuraVacia al desapilar y consultar cima", () =>
        {
            var pila = new PilaEnlazada<string>(capacidadMaxima: 5);
            Afirmar.Verdadero(pila.EstaVacia, "pila nueva");
            Afirmar.Lanza<EstructuraVaciaException>(() => pila.Desapilar(), "Desapilar vacía");
            Afirmar.Lanza<EstructuraVaciaException>(() => pila.Cima(), "Cima vacía");
        }));

        casos.Agregar(new("L02", "Lineales", "Pila respeta capacidad máxima y orden LIFO", () =>
        {
            var pila = new PilaEnlazada<int>(capacidadMaxima: 2);
            pila.Apilar(10);
            pila.Apilar(20);
            Afirmar.Lanza<DesbordamientoEstructuraException>(() => pila.Apilar(30), "Desbordamiento");
            Afirmar.Igual(20, pila.Desapilar(), "primer desapilado (LIFO)");
            Afirmar.Igual(10, pila.Desapilar(), "segundo desapilado (LIFO)");
        }));

        casos.Agregar(new("L03", "Lineales", "Buffer de recepción crece dinámicamente y respeta FIFO", () =>
        {
            var buffer = new BufferRecepcionPropio<int>(capacidadInicial: 2, capacidadMaxima: 5);
            Afirmar.Lanza<EstructuraVaciaException>(() => buffer.ExtraerPrimero(), "Extraer de buffer vacío");
            buffer.Agregar(1);
            buffer.Agregar(2);
            buffer.Agregar(3);
            Afirmar.Verdadero(buffer.Capacidad >= 4, "capacidad tras redimensionar");
            Afirmar.Verdadero(buffer.TotalRedimensionamientos >= 1, "redimensionamientos registrados");
            buffer.Agregar(4);
            buffer.Agregar(5);
            Afirmar.Lanza<DesbordamientoEstructuraException>(() => buffer.Agregar(6), "Desbordamiento de buffer");
            Afirmar.Igual(1, buffer.ExtraerPrimero(), "FIFO primero");
            Afirmar.Igual(2, buffer.ExtraerPrimero(), "FIFO segundo");
            Afirmar.Verdadero(buffer.MemoriaEstimadaBytes > 0, "memoria estimada");
        }));

        casos.Agregar(new("L04", "Lineales", "Cola de prioridad: Express antes que Estándar y desbordamiento", () =>
        {
            var cola = new ColaPrioridadHeap<Pedido>(ComparadoresPaquetes.CompararPrioridadDespacho, 2, 4);
            Afirmar.Lanza<EstructuraVaciaException>(() => cola.Desencolar(), "Desencolar vacía");

            Pedido Crear(string id, string guia, TipoServicio srv, int urg) =>
                new(id, "C1", "Cliente 1", new Paquete(guia, 5.0, 0.1, 76000, srv, urg, "x", "ALM-CDMX", "PR-01"), "ALM-CDMX", "PR-01");

            cola.Encolar(Crear("P-1", "G-EST", TipoServicio.Estandar, 5));
            cola.Encolar(Crear("P-2", "G-EXP1", TipoServicio.Express, 2));
            cola.Encolar(Crear("P-3", "G-EXP5", TipoServicio.Express, 5));
            cola.Encolar(Crear("P-4", "G-EST2", TipoServicio.Estandar, 1));
            Afirmar.Lanza<DesbordamientoEstructuraException>(() => cola.Encolar(Crear("P-5", "G-X", TipoServicio.Estandar, 1)), "Desbordamiento de heap");

            Afirmar.Igual("G-EXP5", cola.Desencolar().Paquete.NumeroGuia, "1° Express crítico");
            Afirmar.Igual("G-EXP1", cola.Desencolar().Paquete.NumeroGuia, "2° Express baja urgencia");
            Afirmar.Igual("G-EST", cola.Desencolar().Paquete.NumeroGuia, "3° Estándar urgente");
            Afirmar.Igual("G-EST2", cola.Desencolar().Paquete.NumeroGuia, "4° Estándar baja urgencia");
            Afirmar.Verdadero(cola.EstaVacia, "cola vacía al final");
        }));

        casos.Agregar(new("L05", "Lineales", "Cola de prioridad redimensiona hasta 100 elementos en orden", () =>
        {
            var cola = new ColaPrioridadHeap<int>((a, b) => a.CompareTo(b), 4, 500);
            for (int i = 100; i >= 1; i--)
                cola.Encolar(i);
            Afirmar.Igual(100, cola.Cantidad, "cantidad tras 100 encolados");
            for (int esperado = 1; esperado <= 100; esperado++)
                Afirmar.Igual(esperado, cola.Desencolar(), $"orden ascendente #{esperado}");
        }));

        casos.Agregar(new("L06", "Lineales", "Arreglo dinámico: inserción, remoción y búsqueda por predicado", () =>
        {
            var arr = new ArregloDinamicoPropio<int>(2);
            arr.Agregar(10);
            arr.Agregar(30);
            arr.InsertarEn(1, 20);
            Afirmar.IgualArreglo([10, 20, 30], arr.ObtenerCopiaArreglo(), "InsertarEn medio");
            Afirmar.Igual(20, arr.RemoverEn(1), "RemoverEn devuelve elemento");
            Afirmar.Igual(1, arr.BuscarIndice(x => x == 30), "BuscarIndice");
            Afirmar.Igual(-1, arr.BuscarIndice(x => x == 99), "BuscarIndice ausente");
        }));

        casos.Agregar(new("L07", "Lineales", "Lista enlazada propia: extremos y eliminación condicional", () =>
        {
            var lista = new ListaEnlazadaPropia<int>();
            lista.AgregarAlFinal(2);
            lista.AgregarAlInicio(1);
            lista.AgregarAlFinal(3);
            Afirmar.IgualArreglo([1, 2, 3], lista.ObtenerTodos(), "orden tras inserciones");
            Afirmar.Verdadero(lista.EliminarPrimeroQue(x => x == 2), "eliminar 2");
            Afirmar.IgualArreglo([1, 3], lista.ObtenerTodos(), "tras eliminar");
            Afirmar.Falso(lista.EliminarPrimeroQue(x => x == 9), "eliminar inexistente");
        }));

        // ===== Estructuras no lineales =====
        casos.Agregar(new("N01", "No lineales", "ABB: búsqueda e eliminación en los tres casos (hoja, un hijo, dos hijos)", () =>
        {
            var abb = new ArbolBinarioBusqueda<int, string>();
            int[] claves = [50, 30, 70, 20, 40, 60, 80, 55];
            foreach (int c in claves)
                abb.Insertar(c, $"Val-{c}");

            Afirmar.Igual(8, abb.Cantidad, "cantidad inicial");
            Afirmar.Verdadero(abb.IntentarBuscar(60, out string? v60, out int cmp) && v60 == "Val-60", "buscar 60");
            Afirmar.Verdadero(cmp > 0, "comparaciones registradas");
            Afirmar.Verdadero(abb.Eliminar(20), "eliminar hoja 20");
            Afirmar.Verdadero(abb.Eliminar(60), "eliminar nodo con un hijo 60");
            Afirmar.Verdadero(abb.ContieneClave(55), "55 sigue presente");
            Afirmar.Verdadero(abb.Eliminar(50), "eliminar raíz con dos hijos 50");
            Afirmar.IgualArreglo(["Val-30", "Val-40", "Val-55", "Val-70", "Val-80"], abb.RecorrerInOrden(), "InOrden ordenado");
            Afirmar.Falso(abb.Eliminar(999), "eliminar ausente");
        }));

        casos.Agregar(new("N02", "No lineales", "Tabla hash: colisiones forzadas y rehashing dinámico", () =>
        {
            var colision = new TablaHash<string, int>(5, _ => 0);
            colision.Insertar("GUIA-A", 1);
            colision.Insertar("GUIA-B", 2);
            colision.Insertar("GUIA-C", 3);
            Afirmar.Verdadero(colision.ColisionesTotales >= 2, "colisiones contabilizadas");
            Afirmar.Verdadero(colision.IntentarBuscar("GUIA-B", out int valB, out int cmpB) && valB == 2, "buscar en cadena");
            Afirmar.Verdadero(cmpB >= 2, "comparaciones en cadena");

            var hash = new TablaHash<string, int>(5);
            int capInicial = hash.CapacidadCubetas;
            for (int i = 0; i < 40; i++)
                hash.Insertar($"G-{i:D4}", i);
            Afirmar.Igual(40, hash.Cantidad, "cantidad tras inserciones");
            Afirmar.Verdadero(hash.CapacidadCubetas > capInicial, "rehashing aumentó cubetas");
            Afirmar.Verdadero(hash.FactorCarga <= 0.75, "factor de carga controlado");
            for (int i = 0; i < 40; i++)
                Afirmar.Verdadero(hash.IntentarBuscar($"G-{i:D4}", out int enc, out _) && enc == i, $"recuperar G-{i:D4}");
        }));

        casos.Agregar(new("N03", "No lineales", "Búsqueda secuencial cuenta comparaciones exactas", () =>
        {
            int[] datos = [10, 25, 30, 45, 60];
            Afirmar.Verdadero(BusquedaSecuencial.IntentarBuscar(datos, x => x == 45, out int enc, out int cmp), "encontrar 45");
            Afirmar.Igual(45, enc, "valor encontrado");
            Afirmar.Igual(4, cmp, "comparaciones hasta 45");
            Afirmar.Falso(BusquedaSecuencial.IntentarBuscar(datos, x => x == 99, out _, out int cmpNo), "no encontrar 99");
            Afirmar.Igual(5, cmpNo, "comparaciones completas");
        }));

        // ===== Grafos y ordenamiento =====
        casos.Agregar(new("G01", "Grafos", "Dijkstra encuentra la ruta mínima y reconstruye recursivamente", () =>
        {
            var grafo = new GrafoPonderado();
            grafo.AgregarNodo(new NodoDistribucion("A", "Almacén A", TipoNodo.Almacen, 0.1f, 0.5f));
            grafo.AgregarNodo(new NodoDistribucion("B", "Centro B", TipoNodo.CentroDistribucion, 0.4f, 0.2f));
            grafo.AgregarNodo(new NodoDistribucion("C", "Clasificación C", TipoNodo.CentroClasificacion, 0.4f, 0.8f));
            grafo.AgregarNodo(new NodoDistribucion("D", "Punto D", TipoNodo.PuntoRecogida, 0.8f, 0.5f));
            grafo.AgregarArista(new AristaVial("A", "B", 10));
            grafo.AgregarArista(new AristaVial("A", "C", 4));
            grafo.AgregarArista(new AristaVial("C", "B", 3));
            grafo.AgregarArista(new AristaVial("B", "D", 15));
            grafo.AgregarArista(new AristaVial("C", "D", 30));

            var ruteo = new ServicioRuteoLogistico(grafo);
            RutaEntrega ruta = ruteo.CalcularRutaOptima("A", "D");
            Afirmar.Verdadero(ruta.ExisteRuta, "existe ruta");
            Afirmar.Igual(22.0, ruta.DistanciaTotalKm, "distancia mínima");
            Afirmar.IgualArreglo(["A", "C", "B", "D"], ruta.SecuenciaNodos.Select(n => n.Id).ToArray(), "secuencia óptima");
            Afirmar.Verdadero(ruta.PasosDijkstra.Length > 0, "traza Dijkstra");
            Afirmar.Contiene(ruta.HojaDeRutaTexto, "HOJA DE RUTA", "hoja de ruta");
        }));

        casos.Agregar(new("G02", "Grafos", "Grafo no conexo devuelve ExisteRuta=false sin colapsar", () =>
        {
            var grafo = new GrafoPonderado();
            grafo.AgregarNodo(new NodoDistribucion("N1", "Almacén", TipoNodo.Almacen, 0.1f, 0.1f));
            grafo.AgregarNodo(new NodoDistribucion("N2", "Centro", TipoNodo.CentroDistribucion, 0.3f, 0.3f));
            grafo.AgregarNodo(new NodoDistribucion("ISLA", "Punto aislado", TipoNodo.PuntoRecogida, 0.9f, 0.9f));
            grafo.AgregarArista(new AristaVial("N1", "N2", 50));
            RutaEntrega ruta = new ServicioRuteoLogistico(grafo).CalcularRutaOptima("N1", "ISLA");
            Afirmar.Falso(ruta.ExisteRuta, "no existe ruta");
            Afirmar.Verdadero(double.IsPositiveInfinity(ruta.DistanciaTotalKm), "distancia infinita");
            Afirmar.Igual(0, ruta.SecuenciaNodos.Length, "sin secuencia");
            Afirmar.Contiene(ruta.Mensaje, "no conexo", "mensaje de no conexo");
        }));

        casos.Agregar(new("G03", "Grafos", "Matriz de adyacencia y eliminación de nodo en cascada", () =>
        {
            var grafo = new GrafoPonderado();
            grafo.AgregarNodo(new NodoDistribucion("N1", "Nodo 1", TipoNodo.Almacen, 0.1f, 0.1f));
            grafo.AgregarNodo(new NodoDistribucion("N2", "Nodo 2", TipoNodo.CentroClasificacion, 0.5f, 0.5f));
            grafo.AgregarNodo(new NodoDistribucion("N3", "Nodo 3", TipoNodo.PuntoRecogida, 0.9f, 0.9f));
            grafo.AgregarArista(new AristaVial("N1", "N2", 12.0));
            grafo.AgregarArista(new AristaVial("N2", "N3", 18.0));
            double[,] matriz = grafo.ObtenerMatrizAdyacencia(out string[] headers);
            Afirmar.IgualArreglo(["N1", "N2", "N3"], headers, "encabezados");
            Afirmar.Igual(12.0, matriz[0, 1], "peso N1->N2");
            Afirmar.Verdadero(double.IsPositiveInfinity(matriz[0, 2]), "sin conexión N1->N3");
            Afirmar.Verdadero(grafo.EliminarNodo("N2"), "eliminar N2");
            Afirmar.Igual(2, grafo.CantidadNodos, "nodos restantes");
            Afirmar.Igual(0, grafo.ObtenerAdyacentes("N1").Length, "aristas incidentes eliminadas");
        }));

        casos.Agregar(new("G04", "Grafos", "Edición del lienzo: reposicionar con límites y eliminar una arista", () =>
        {
            var ruteo = new ServicioRuteoLogistico();
            ruteo.AgregarNodo(new NodoDistribucion("X1", "X1", TipoNodo.CentroClasificacion, 0.2f, 0.2f));
            ruteo.AgregarNodo(new NodoDistribucion("X2", "X2", TipoNodo.CentroDistribucion, 0.5f, 0.5f));
            ruteo.AgregarArista(new AristaVial("X1", "X2", 40));
            ruteo.MoverNodo("X2", 5f, -3f);
            NodoDistribucion x2 = Afirmar.NoNulo(ruteo.ObtenerNodo("X2"), "X2 existe");
            Afirmar.Verdadero(x2.PosX <= 0.96f && x2.PosY >= 0.05f, "coordenadas normalizadas");
            Afirmar.Verdadero(ruteo.EliminarArista("X1", "X2"), "eliminar arista");
            Afirmar.Igual(0, ruteo.Grafo.ObtenerAdyacentes("X1").Length, "arista retirada");
        }));

        casos.Agregar(new("O01", "Ordenamiento", "QuickSort y MergeSort: arreglo vacío, unitario y repetidos", () =>
        {
            var quick = new QuickSortOrdenador<int>();
            var merge = new MergeSortOrdenador<int>();
            int[] vacio = [];
            Afirmar.Igual(0L, quick.Ordenar(vacio, (a, b) => a.CompareTo(b)), "QuickSort vacío");
            Afirmar.Igual(0L, merge.Ordenar(vacio, (a, b) => a.CompareTo(b)), "MergeSort vacío");
            int[] uno = [42];
            quick.Ordenar(uno, (a, b) => a.CompareTo(b));
            Afirmar.IgualArreglo([42], uno, "unitario");
            int[] repetidos = [9, 5, 5, 3, 9, 1, 3, 1];
            quick.Ordenar(repetidos, (a, b) => a.CompareTo(b));
            Afirmar.IgualArreglo([1, 1, 3, 3, 5, 5, 9, 9], repetidos, "repetidos QuickSort");
            int[] otro = [9, 5, 5, 3, 9, 1, 3, 1];
            merge.Ordenar(otro, (a, b) => a.CompareTo(b));
            Afirmar.IgualArreglo([1, 1, 3, 3, 5, 5, 9, 9], otro, "repetidos MergeSort");
        }));

        casos.Agregar(new("O02", "Ordenamiento", "QuickSort ordena 100,000 paquetes por peso", () =>
        {
            Paquete[] lote = GeneradorDatosAleatorios.GenerarLotePaquetes(100_000, semilla: 99);
            Comparison<Paquete> cmp = ComparadoresPaquetes.ObtenerComparadorOrdenamiento(CriterioOrdenamiento.Peso);
            long comparaciones = new QuickSortOrdenador<Paquete>().Ordenar(lote, cmp);
            Afirmar.Verdadero(comparaciones > 0, "comparaciones registradas");
            for (int i = 1; i < lote.Length; i++)
                Afirmar.Verdadero(cmp(lote[i - 1], lote[i]) <= 0, $"orden en posición {i}");
        }));

        casos.Agregar(new("O03", "Ordenamiento", "Banco de pruebas 10k / 50k / 100k produce resultados verificados", () =>
        {
            var benchmark = new BenchmarkService();
            var (ordenamientos, busquedas) = benchmark.EjecutarBateriaCompletaAsync(CriterioOrdenamiento.Peso).GetAwaiter().GetResult();
            Afirmar.Igual(9, ordenamientos.Length, "9 mediciones de ordenamiento (3 tamaños x 3 algoritmos)");
            Afirmar.Igual(3, busquedas.Length, "3 mediciones de búsqueda");
            for (int i = 0; i < ordenamientos.Length; i++)
                Afirmar.Verdadero(ordenamientos[i].VerificadoOrdenado, $"lote {ordenamientos[i].TamanoLote} verificado");
        }));

        // ===== Dominio =====
        casos.Agregar(new("D01", "Dominio", "La jerarquía de la red tiene 4 niveles con etiquetas en español", () =>
        {
            Afirmar.Igual(4, Enum.GetValues<TipoNodo>().Length, "cantidad de niveles");
            Afirmar.Igual("Almacén", TipoNodo.Almacen.Etiqueta(), "etiqueta Almacén");
            Afirmar.Igual("Centro de Clasificación", TipoNodo.CentroClasificacion.Etiqueta(), "etiqueta clasificación");
            Afirmar.Igual("Centro de Distribución", TipoNodo.CentroDistribucion.Etiqueta(), "etiqueta distribución");
            Afirmar.Igual("Punto de Recogida", TipoNodo.PuntoRecogida.Etiqueta(), "etiqueta recogida");
        }));

        casos.Agregar(new("D02", "Dominio", "Todo paquete exige un almacén de origen válido", () =>
        {
            Afirmar.Lanza<ArgumentException>(() => new Paquete("G-1", 1, 0.1, 76000, TipoServicio.Estandar, 1, "x", " "), "almacén vacío");
            Afirmar.Lanza<ArgumentOutOfRangeException>(() => new Paquete("G-2", 0, 0.1, 76000, TipoServicio.Estandar, 1, "x", "ALM-CDMX"), "peso cero");
            var ok = new Paquete("g-3", 2, 0.1, 76000, TipoServicio.Express, 9, "x", "alm-gdl", "pr-01");
            Afirmar.Igual("ALM-GDL", ok.AlmacenOrigenId, "almacén normalizado");
            Afirmar.Igual(5, ok.NivelUrgencia, "urgencia acotada a 5");
        }));

        // ===== Logística: reglas de negocio =====
        casos.Agregar(new("R01", "Logística", "Demo: paquetes repartidos entre almacenes CDMX y GDL", () =>
        {
            Escenario e = Escenario.Crear();
            Pedido[] todos = e.Almacen.ObtenerTodosLosPedidos();
            Afirmar.Igual(10, todos.Length, "10 pedidos de demostración");
            int cdmx = 0, gdl = 0;
            for (int i = 0; i < todos.Length; i++)
            {
                if (todos[i].NodoOrigenId == "ALM-CDMX") cdmx++;
                else if (todos[i].NodoOrigenId == "ALM-GDL") gdl++;
            }
            Afirmar.Verdadero(cdmx > 0 && gdl > 0, "ambos almacenes contienen paquetes");
            Afirmar.Igual(6, e.Almacen.ObtenerColaPrioridadOrdenada().Length, "6 clasificados en cola");
        }));

        casos.Agregar(new("R02", "Logística", "Un paquete NO sale de un almacén donde no reside (sin redirección)", () =>
        {
            Escenario e = Escenario.Crear();
            AlmacenOrigenInvalidoException ex = Afirmar.Lanza<AlmacenOrigenInvalidoException>(
                () => e.Despacho.DespacharConRuta("PED-1001", "ALM-GDL", "VEH-CDMX-04", redirigirAlAlmacenCorrecto: false),
                "despacho desde almacén incorrecto");
            Afirmar.Igual("ALM-GDL", ex.AlmacenSeleccionadoId, "almacén seleccionado reportado");
            Afirmar.Igual("ALM-CDMX", ex.AlmacenRealId, "almacén real reportado");
            Afirmar.NoNulo(e.Almacen.BuscarPendiente("PED-1001"), "el paquete sigue pendiente");
        }));

        casos.Agregar(new("R03", "Logística", "Un despacho desde almacén incorrecto se redirige al almacén real", () =>
        {
            Escenario e = Escenario.Crear();
            ResultadoDespachoConsolidado r = e.Despacho.DespacharConRuta("PED-1001", "ALM-GDL", "VEH-CDMX-04");
            Afirmar.Verdadero(r.AlmacenRedirigido, "marca de redirección");
            Afirmar.Igual("ALM-CDMX", r.AlmacenRealId, "almacén real");
            Afirmar.Igual("ALM-CDMX", r.Ruta.SecuenciaNodos[0].Id, "Dijkstra inicia en el almacén real");
            Afirmar.Contiene(r.HojaDeRutaConsolidada, "redirigió", "aviso en hoja de ruta");
        }));

        casos.Agregar(new("R04", "Logística", "Consolidación: sube pendientes del mismo almacén sobre la ruta y omite otro almacén", () =>
        {
            Escenario e = Escenario.Crear();
            int pendientesAntes = e.Almacen.ObtenerPendientes().Length;
            ResultadoDespachoConsolidado r = e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-CDMX-04");

            Afirmar.Igual("ALM-CDMX", r.Ruta.SecuenciaNodos[0].Id, "origen de Dijkstra");
            Afirmar.Igual("PR-01", r.Ruta.SecuenciaNodos[^1].Id, "destino de Dijkstra");

            // Regla: todo consolidado debe ser del mismo almacén y tener destino sobre la ruta
            for (int i = 1; i < r.PedidosCargados.Length; i++)
            {
                Pedido c = r.PedidosCargados[i];
                Afirmar.Igual("ALM-CDMX", c.NodoOrigenId, $"{c.Id} reside en el almacén de salida");
                Afirmar.Verdadero(RutaContiene(r, c.NodoDestinoId), $"{c.Id} tiene destino sobre la ruta");
            }

            // Completitud: los pendientes de ALM-CDMX con destino en la ruta sí deben subir
            Afirmar.Verdadero(ContienePedido(r.PedidosCargados, "PED-1006"), "PED-1006 (CDMX -> PR-01) consolidado");
            Afirmar.Verdadero(ContienePedido(r.PedidosCargados, "PED-1010"), "PED-1010 en buffer (CDMX -> PR-01) consolidado");
            Afirmar.Igual(RutaContiene(r, "CD-TOL"), ContienePedido(r.PedidosCargados, "PED-1002"), "PED-1002 sube solo si CD-TOL está en la ruta");
            Afirmar.Igual(RutaContiene(r, "PR-02"), ContienePedido(r.PedidosCargados, "PED-1004"), "PED-1004 sube solo si PR-02 está en la ruta");

            // Otro almacén: PED-1003 (GDL -> PR-01) NUNCA se sube
            Afirmar.Falso(ContienePedido(r.PedidosCargados, "PED-1003"), "PED-1003 de GDL NO se sube");
            Afirmar.Verdadero(ContienePedido(r.PedidosOmitidosOtroAlmacen, "PED-1003"), "PED-1003 reportado como otro almacén");

            Afirmar.Igual(pendientesAntes - r.PedidosCargados.Length, e.Almacen.ObtenerPendientes().Length, "pendientes retirados");
            Afirmar.Contiene(r.HojaDeRutaConsolidada, "CARGA TOTAL", "carga total en hoja");
            Afirmar.Contiene(r.HojaDeRutaConsolidada, "PARADA 1", "parada detallada en hoja");
        }));

        casos.Agregar(new("R05", "Logística", "Consolidación respeta capacidad y reporta omitidos por peso", () =>
        {
            Escenario e = Escenario.Crear();
            e.Almacen.RegistrarVehiculo(new Vehiculo("VEH-MINI", "MINI-01", "Moto cargo", 15.0, 1.0, "ALM-CDMX"));
            ResultadoDespachoConsolidado r = e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-MINI");
            Afirmar.Igual(1, r.PedidosCargados.Length, "solo el principal cabe (12.5 kg de 15 kg)");
            Afirmar.Verdadero(ContienePedido(r.PedidosOmitidosCapacidad, "PED-1006"), "PED-1006 (14 kg) excede la capacidad restante");
            Afirmar.Verdadero(ContienePedido(r.PedidosOmitidosCapacidad, "PED-1010"), "PED-1010 (9.8 kg) excede la capacidad restante");
            Afirmar.Verdadero(r.CargaTotalKg <= 15.0, "carga dentro de capacidad");
        }));

        casos.Agregar(new("R06", "Logística", "Rollback del despacho consolidado devuelve paquetes y vehículo al estado previo", () =>
        {
            Escenario e = Escenario.Crear();
            int pendientesAntes = e.Almacen.ObtenerPendientes().Length;
            ResultadoDespachoConsolidado r = e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-CDMX-04");
            int cargados = r.PedidosCargados.Length;
            for (int i = 0; i < cargados; i++)
                e.Almacen.RevertirUltimaOperacion();
            Afirmar.Igual(pendientesAntes, e.Almacen.ObtenerPendientes().Length, "pendientes restaurados");
            Afirmar.Igual(0, e.Almacen.ObtenerVehiculo("VEH-CDMX-04")!.CantidadPedidos, "vehículo vacío tras rollback");
            Afirmar.Igual(EstadoPedido.EnColaDespacho, e.Almacen.BuscarPendiente("PED-1001")!.Estado, "estado restaurado");
        }));

        casos.Agregar(new("R07", "Logística", "Sin ruta al destino: el paquete permanece pendiente", () =>
        {
            Escenario e = Escenario.Crear();
            var paquete = new Paquete("GUIA-AISL", 3.0, 0.05, 76000, TipoServicio.Express, 5, "Aislado", "ALM-CDMX", "PR-AISL");
            e.Almacen.RegistrarPedidoEnRecepcion(new Pedido("PED-9001", "CLI-001", "Azteca", paquete, "ALM-CDMX", "PR-AISL"));
            Afirmar.Lanza<RutaNoEncontradaException>(() => e.Despacho.DespacharConRuta("PED-9001", "ALM-CDMX", "VEH-CDMX-04"), "sin ruta");
            Afirmar.NoNulo(e.Almacen.BuscarPendiente("PED-9001"), "sigue pendiente");
        }));

        casos.Agregar(new("R08", "Logística", "Eliminar un almacén con paquetes almacenados queda bloqueado", () =>
        {
            Escenario e = Escenario.Crear();
            NodoConPaquetesException ex = Afirmar.Lanza<NodoConPaquetesException>(
                () => e.Edicion.EliminarNodoSeguro("ALM-CDMX"), "eliminar almacén con stock");
            Afirmar.Verdadero(ex.PaquetesAlmacenados > 0, "paquetes almacenados reportados");
            Afirmar.Falso(ex.RequiereReemplazo, "no se ofrece reemplazo para stock físico");
            Afirmar.NoNulo(e.Ruteo.ObtenerNodo("ALM-CDMX"), "el almacén sigue en la red");
        }));

        casos.Agregar(new("R09", "Logística", "Eliminar un punto con destinos exige nodo de reemplazo y reasigna", () =>
        {
            Escenario e = Escenario.Crear();
            NodoConPaquetesException ex = Afirmar.Lanza<NodoConPaquetesException>(
                () => e.Edicion.EliminarNodoSeguro("PR-01"), "eliminar PR-01 sin reemplazo");
            Afirmar.Verdadero(ex.RequiereReemplazo, "se solicita reemplazo");
            Afirmar.Igual(4, ex.PaquetesConDestino, "4 pedidos con destino PR-01");

            ResultadoEliminacionNodo r = e.Edicion.EliminarNodoSeguro("PR-01", "PR-02");
            Afirmar.Igual(4, r.PaquetesReasignados, "destinos reasignados");
            Afirmar.Igual("PR-02", r.NodoReemplazoId, "reemplazo registrado");
            Afirmar.Nulo(e.Ruteo.ObtenerNodo("PR-01"), "PR-01 eliminado");
            Afirmar.Igual("PR-02", e.Almacen.BuscarPendiente("PED-1001")!.NodoDestinoId, "PED-1001 ahora va a PR-02");
            Afirmar.Verdadero(r.AristasEliminadas > 0, "aristas incidentes retiradas en cascada");
        }));

        casos.Agregar(new("R10", "Logística", "No se reasigna a un almacén como destino", () =>
        {
            Escenario e = Escenario.Crear();
            Afirmar.Lanza<LogisticaException>(() => e.Edicion.EliminarNodoSeguro("PR-01", "ALM-GDL"), "reemplazo tipo almacén");
            Afirmar.Lanza<LogisticaException>(() => e.Edicion.EliminarNodoSeguro("PR-01", "PR-01"), "reemplazo igual al eliminado");
        }));

        casos.Agregar(new("R11", "Logística", "Nodo creado en el lienzo queda enlazado y es ruteable", () =>
        {
            Escenario e = Escenario.Crear();
            e.Ruteo.AgregarNodo(new NodoDistribucion("PR-NUEVO", "Punto nuevo", TipoNodo.PuntoRecogida, 0.5f, 0.1f));
            e.Ruteo.AgregarArista(new AristaVial("ALM-GDL", "PR-NUEVO", 30));
            RutaEntrega ruta = e.Ruteo.CalcularRutaOptima("ALM-GDL", "PR-NUEVO");
            Afirmar.Verdadero(ruta.ExisteRuta, "ruta hacia nodo nuevo");
            Afirmar.Igual(30.0, ruta.DistanciaTotalKm, "distancia directa");
        }));

        casos.Agregar(new("R12", "Logística", "Eliminar una arista del lienzo cambia la ruta óptima", () =>
        {
            Escenario e = Escenario.Crear();
            RutaEntrega antes = e.Ruteo.CalcularRutaOptima("ALM-CDMX", "PR-01");
            Afirmar.Verdadero(e.Ruteo.EliminarArista("CLA-CDMX", "CD-PUE"), "eliminar CLA-CDMX <-> CD-PUE");
            RutaEntrega despues = e.Ruteo.CalcularRutaOptima("ALM-CDMX", "PR-01");
            Afirmar.Verdadero(despues.ExisteRuta, "sigue existiendo otra ruta");
            Afirmar.Verdadero(despues.DistanciaTotalKm > antes.DistanciaTotalKm, "la ruta alterna es más larga");
        }));

        // ===== Flota por almacén y validación de rutas (Módulos 2 y 4) =====
        casos.Agregar(new("V01", "Logística", "Cada almacén tiene su propia flota independiente", () =>
        {
            Escenario e = Escenario.Crear();
            Vehiculo[] cdmx = e.Almacen.ObtenerFlotaPorAlmacen("ALM-CDMX");
            Vehiculo[] gdl = e.Almacen.ObtenerFlotaPorAlmacen("ALM-GDL");
            Afirmar.Igual(4, cdmx.Length, "4 camiones en CDMX");
            Afirmar.Igual(4, gdl.Length, "4 camiones en GDL");
            Afirmar.Verdadero(cdmx[0] != gdl[0], "objetos distintos");
            for (int i = 0; i < gdl.Length; i++)
                Afirmar.Igual(0.0, gdl[i].CargaActualKg, $"GDL sin carga inicial #{i}");
        }));

        casos.Agregar(new("V02", "Logística", "Cargar en un camión de CDMX no altera el peso de los camiones de GDL", () =>
        {
            Escenario e = Escenario.Crear();
            e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-CDMX-04");
            Vehiculo cargado = Afirmar.NoNulo(e.Almacen.ObtenerVehiculo("VEH-CDMX-04"), "camión CDMX");
            Afirmar.Verdadero(cargado.CargaActualKg > 0, "camión CDMX cargado");
            Vehiculo[] gdl = e.Almacen.ObtenerFlotaPorAlmacen("ALM-GDL");
            for (int i = 0; i < gdl.Length; i++)
                Afirmar.Igual(0.0, gdl[i].CargaActualKg, $"camión GDL {gdl[i].Id} sin cambios");
        }));

        casos.Agregar(new("V03", "Logística", "Un camión de otro almacén no puede despachar el paquete", () =>
        {
            Escenario e = Escenario.Crear();
            Afirmar.Lanza<LogisticaException>(
                () => e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-GDL-04"),
                "camión de GDL para paquete de CDMX");
            Afirmar.NoNulo(e.Almacen.BuscarPendiente("PED-1001"), "el paquete sigue pendiente");
        }));

        casos.Agregar(new("V05", "Logística", "Diagnóstico: si el paquete está en otro almacén, se indica dónde está", () =>
        {
            Escenario e = Escenario.Crear();
            string diagnostico = e.Despacho.DescribirPaquetesRuta("ALM-GDL", "PR-02");
            Afirmar.Contiene(diagnostico, "Almacén Central CDMX", "indica el almacén donde está el paquete");
        }));

        casos.Agregar(new("V06", "Logística", "Ruta cancelada si no hay paquetes con ese destino en ninguna ubicación", () =>
        {
            Escenario e = Escenario.Crear();
            SeleccionRutaInvalidaException ex = Afirmar.Lanza<SeleccionRutaInvalidaException>(
                () => e.Despacho.ValidarSeleccionRuta("ALM-CDMX", "PR-AISL"), "destino sin paquetes");
            Afirmar.Contiene(ex.Message, "No hay paquetes con destino a PR-AISL", "mensaje de cancelación");
        }));

        casos.Agregar(new("V07", "Logística", "Ruta permitida cuando el origen sí tiene paquetes para el destino", () =>
        {
            Escenario e = Escenario.Crear();
            e.Despacho.ValidarSeleccionRuta("ALM-CDMX", "PR-01");
            e.Despacho.ValidarSeleccionRuta("ALM-GDL", "PR-01");
        }));

        casos.Agregar(new("V08", "Logística", "Desglose por parada: cada paquete consolidado se entrega en su vértice", () =>
        {
            Escenario e = Escenario.Crear();
            RutaEntrega ruta = e.Ruteo.CalcularRutaOptima("ALM-CDMX", "PR-01");
            Pedido[] paquetes = e.Despacho.ObtenerPaquetesConsolidables("ALM-CDMX", ruta);
            Afirmar.Verdadero(ContienePedido(paquetes, "PED-1001"), "incluye PED-1001");
            Afirmar.Verdadero(ContienePedido(paquetes, "PED-1006"), "incluye PED-1006");
            Afirmar.Falso(ContienePedido(paquetes, "PED-1003"), "excluye PED-1003 (GDL)");
            EntregaParada[] entregas = e.Despacho.ObtenerEntregasPorParada(ruta, paquetes);
            Afirmar.Igual(paquetes.Length, entregas.Length, "una entrega por paquete");
            for (int i = 0; i < entregas.Length; i++)
            {
                Afirmar.Igual(entregas[i].Pedido.NodoDestinoId, entregas[i].Nodo.Id, $"entrega #{i} en su vértice");
                Afirmar.Verdadero(entregas[i].IndiceParada >= 1, $"entrega #{i} en una parada posterior al origen");
            }
        }));

        // ===== Entrega del recorrido, pila y distancias (ajustes de lógica) =====
        casos.Agregar(new("E01", "Logística", "Entrega en ruta: solo se dejan los paquetes cuyas paradas están en la ruta", () =>
        {
            Escenario e = Escenario.Crear();
            e.Despacho.DespacharConRuta("PED-1002", "ALM-CDMX", "VEH-CDMX-04");   // destino CD-TOL, fuera de la ruta a PR-01
            e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-CDMX-04");   // destino PR-01; consolida PED-1004, 1006 y 1010
            Vehiculo camion = Afirmar.NoNulo(e.Almacen.ObtenerVehiculo("VEH-CDMX-04"), "camión");
            Afirmar.Igual(5, camion.CantidadPedidos, "cinco paquetes a bordo antes de la ruta");

            Pedido[] entregados = e.Despacho.EntregarEnRuta("VEH-CDMX-04", "ALM-CDMX", "PR-01");
            Afirmar.Igual(4, entregados.Length, "entrega los cuatro con parada en la ruta");
            Afirmar.Igual(1, camion.CantidadPedidos, "queda a bordo un paquete");
            Afirmar.Igual("PED-1002", camion.ObtenerPedidosAsignados()[0].Id, "PED-1002 sigue en el camión");
            Afirmar.Igual(EstadoPedido.Entregado, PedidoPorId(e.Almacen.ObtenerTodosLosPedidos(), "PED-1001").Estado, "PED-1001 entregado");
        }));

        casos.Agregar(new("E02", "Logística", "Revertir tras una entrega omite las entregas definitivas y deshace la última operación reversible", () =>
        {
            Escenario e = Escenario.Crear();
            e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-CDMX-04");
            e.Despacho.EntregarEnRuta("VEH-CDMX-04", "ALM-CDMX", "PR-01");

            ResultadoReversion r = e.Almacen.RevertirUltimaOperacion();
            Afirmar.Verdadero(r.Advertencias.Length > 0, "se informan las entregas que no se pueden revertir");
            Afirmar.Igual("PED-1005", r.Revertida.PedidoId, "se deshace la última operación reversible");
            Afirmar.Verdadero(e.Almacen.ObtenerRegistrosDefinitivos().Length > 0, "las entregas quedan como registro definitivo");
            Afirmar.Igual(EstadoPedido.Entregado, PedidoPorId(e.Almacen.ObtenerTodosLosPedidos(), "PED-1001").Estado, "PED-1001 sigue entregado");
        }));

        casos.Agregar(new("E03", "Logística", "Sin paquetes a bordo con parada en la ruta, la entrega se rechaza", () =>
        {
            Escenario e = Escenario.Crear();
            e.Despacho.DespacharConRuta("PED-1002", "ALM-CDMX", "VEH-CDMX-04");   // destino CD-TOL, fuera de la ruta a PR-01
            Afirmar.Lanza<LogisticaException>(
                () => e.Despacho.EntregarEnRuta("VEH-CDMX-04", "ALM-CDMX", "PR-01"), "ninguna parada coincide");
            Afirmar.Igual(1, e.Almacen.ObtenerVehiculo("VEH-CDMX-04")!.CantidadPedidos, "el paquete sigue a bordo");
        }));

        casos.Agregar(new("E04", "Grafos", "Una arista con distancia 0 se rechaza con mensaje explícito (no se corrige a 1)", () =>
        {
            ArgumentOutOfRangeException ex = Afirmar.Lanza<ArgumentOutOfRangeException>(
                () => new AristaVial("ALM-CDMX", "CLA-CDMX", 0), "distancia cero");
            Afirmar.Contiene(ex.Message, "mayor a 0", "mensaje de distancia");
        }));

        casos.Agregar(new("E05", "Logística", "Diagnóstico: paquete dentro de su almacén sin camión, ruta calculable pero sin entrega", () =>
        {
            Escenario e = Escenario.Crear();
            e.Despacho.ValidarSeleccionRuta("ALM-CDMX", "PR-01");
            string diagnostico = e.Despacho.DescribirPaquetesRuta("ALM-CDMX", "PR-01");
            Afirmar.Contiene(diagnostico, "Debe subir a un camión", "paquete pendiente en su almacén");
            Afirmar.Falso(e.Despacho.PuedeEntregarEnRuta("VEH-CDMX-04", "ALM-CDMX", "PR-01"), "sin camión no hay entrega");
        }));

        casos.Agregar(new("E06", "Logística", "Diagnóstico: paquete de otro almacén, se indica dónde está y no sale desde el origen", () =>
        {
            Escenario e = Escenario.Crear();
            string diagnostico = e.Despacho.DescribirPaquetesRuta("ALM-GDL", "PR-01");
            Afirmar.Contiene(diagnostico, "está dentro de ALM-CDMX", "indica el almacén real");
            Afirmar.Contiene(diagnostico, "No puede salir desde ALM-GDL", "no sale desde el origen");
        }));

        casos.Agregar(new("E07", "Logística", "Ruta cancelada si todos los paquetes de ese destino ya fueron entregados", () =>
        {
            Escenario e = Escenario.Crear();
            e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-CDMX-04");
            e.Despacho.EntregarEnRuta("VEH-CDMX-04", "ALM-CDMX", "PR-01");   // también entrega PED-1004 en PR-02
            SeleccionRutaInvalidaException ex = Afirmar.Lanza<SeleccionRutaInvalidaException>(
                () => e.Despacho.ValidarSeleccionRuta("ALM-CDMX", "PR-02"), "destino ya entregado");
            Afirmar.Contiene(ex.Message, "ya fueron entregados", "mensaje de cancelación por entrega");
        }));

        casos.Agregar(new("E08", "Logística", "Un camión con paquetes pendientes por entregar aparece en la lista de carga", () =>
        {
            Escenario e = Escenario.Crear();
            Afirmar.Igual(0, e.Almacen.ObtenerVehiculosConCarga().Length, "sin camiones con carga al inicio");
            e.Despacho.DespacharConRuta("PED-1001", "ALM-CDMX", "VEH-CDMX-04");
            Vehiculo[] conCarga = e.Almacen.ObtenerVehiculosConCarga();
            Afirmar.Igual(1, conCarga.Length, "un camión con carga tras despachar");
            Afirmar.Igual("VEH-CDMX-04", conCarga[0].Id, "es el camión que despachó");
            Afirmar.Igual(0, e.Almacen.ObtenerPedidosEntregados().Length, "aún no hay entregas");
        }));

        return casos.ObtenerCopiaArreglo();
    }

    private static Pedido PedidoPorId(Pedido[] pedidos, string id)
    {
        for (int i = 0; i < pedidos.Length; i++)
        {
            if (pedidos[i].Id == id)
                return pedidos[i];
        }
        throw new AfirmacionFallidaException($"No existe el pedido {id}.");
    }

    private static bool RutaContiene(ResultadoDespachoConsolidado r, string nodoId)
    {
        for (int i = 0; i < r.Ruta.SecuenciaNodos.Length; i++)
        {
            if (r.Ruta.SecuenciaNodos[i].Id == nodoId)
                return true;
        }
        return false;
    }

    private static bool ContienePedido(Pedido[] pedidos, string pedidoId)
    {
        for (int i = 0; i < pedidos.Length; i++)
        {
            if (pedidos[i].Id == pedidoId)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Escenario aislado con la demostración cargada, usado por cada caso de logística.
    /// </summary>
    private sealed class Escenario
    {
        public ServicioAlmacenDespacho Almacen { get; }
        public ServicioCatalogoIndexacion Catalogo { get; }
        public ServicioRuteoLogistico Ruteo { get; }
        public ServicioDespachoRuta Despacho { get; }
        public ServicioEdicionRed Edicion { get; }

        private Escenario()
        {
            Almacen = new ServicioAlmacenDespacho();
            Catalogo = new ServicioCatalogoIndexacion();
            Ruteo = new ServicioRuteoLogistico();
            GeneradorDatosAleatorios.CargarDatosDemostracion(Almacen, Catalogo, Ruteo);
            Despacho = new ServicioDespachoRuta(Almacen, Ruteo);
            Edicion = new ServicioEdicionRed(Ruteo, Almacen);
        }

        public static Escenario Crear() => new();
    }
}
