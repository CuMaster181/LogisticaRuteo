# Sistema de Gestión Logística y Ruteo Dinámico de Envíos

**Proyecto Integrador — Tecnológico Nacional de México (TecNM) · Informática III Semestre**

Plataforma de escritorio en **C# / .NET 10 (`Windows Forms`)** diseñada bajo arquitectura limpia y principios **SOLID**, orientada a la administración integral de recepción de paquetería, despacho priorizado por nivel de servicio, indexación de guías en memoria, cálculo de rutas óptimas sobre redes logísticas ponderadas y evaluación empírica de complejidad algorítmica.

Evaluado por las asignaturas:
- **AED-1026 — Estructura de Datos**
- **IFE-1015 — Fundamentos / Ingeniería de Software**

---

## Política Estricta: Cero Cajas Negras

En el núcleo de estructuras de datos (`LogisticaRuteo.DataStructures`) y en la lógica algorítmica del sistema **no se utiliza ninguna colección nativa de .NET** (`List<T>`, `Stack<T>`, `Queue<T>`, `PriorityQueue<T, P>`, `Dictionary<K, V>`, `SortedDictionary<K, V>`, `HashSet<T>`, `LinkedList<T>`, `Array.Sort` ni `LINQ.OrderBy`).  
Todas las estructuras lineales, no lineales, grafos, búsquedas y ordenamientos fueron implementados **desde cero** mediante arreglos dinámicos con control explícito de capacidad/redimensionamiento y nodos enlazados propios:

| Estructura / Algoritmo | Clase Implementada | Fundamento Interno | Complejidad Promedio |
| :--- | :--- | :--- | :--- |
| Arreglo Dinámico | `ArregloDinamicoPropio<T>` | Arreglo crudo `T[]` con crecimiento 2x | $O(1)$ amortizado |
| Lista Enlazada | `ListaEnlazadaPropia<T>` | Punteros `NodoLista<T>` | $O(1)$ inserción / $O(n)$ búsqueda |
| Buffer de Recepción | `BufferRecepcionPropio<T>` | Arreglo dinámico acotado + telemetría de memoria | $O(1)$ inserción |
| Cola de Prioridad | `ColaPrioridadHeap<T>` | Montículo Binario (Binary Heap) sobre `T[]` | $O(\log n)$ encolar / desencolar |
| Pila de Auditoría | `PilaEnlazada<T>` | Nodos enlazados `NodoPila<T>` (LIFO) | $O(1)$ apilar / desapilar |
| Árbol Binario de Búsqueda | `ArbolBinarioBusqueda<TKey, TValue>` | Nodos `NodoABB` con eliminación de 3 casos | $O(\log n)$ búsqueda / inserción |
| Tabla de Dispersión | `TablaHash<TKey, TValue>` | Hash polinomial + Knuth y encadenamiento separado | $O(1)$ búsqueda / inserción |
| Búsqueda Secuencial | `BusquedaSecuencial` | Recorrido lineal comparativo | $O(n)$ |
| Grafo Ponderado | `GrafoPonderado` | Listas de adyacencia propias + Matriz exportable | $O(V + E)$ espacio |
| Ruteo Óptimo + Hoja Ruta | `ServicioRuteoLogistico` | Dijkstra sobre `ColaPrioridadHeap` + recursión pura | $O((V + E)\log V)$ |
| Ordenamiento Rápido | `QuickSortOrdenador<T>` | Hoare + Mediana de 3 + recursión de cola acotada | $O(n \log n)$ |
| Ordenamiento por Mezcla | `MergeSortOrdenador<T>` | Arreglo auxiliar único $O(n)$ | $O(n \log n)$ peor caso |
| Ordenamiento Cuadrático | `InsertionSortOrdenador<T>` | Inserción directa para contraste empírico | $O(n^2)$ |

---

## Equipo de Trabajo y Roles

| Rol | Enfoque Principal | Responsabilidades Clave |
| :--- | :--- | :--- |
| **Integrante A** | Lead de Arquitectura, Algoritmos de Ruteo & Gestión | Estudio de viabilidad, costo/beneficio, matriz de riesgos, Gantt, diagramas UML de clases, `GrafoPonderado`, Dijkstra, `BenchmarkService`, refactorización SOLID y documentación XML. |
| **Integrante B** | Lead de Gestión de Datos, Despacho & QA | Requerimientos IEEE 830, casos de uso, `BufferRecepcionPropio`, `ColaPrioridadHeap`, `PilaEnlazada`, `ArbolBinarioBusqueda`, `TablaHash`, reconstrucción recursiva de ruta y suite de pruebas `xUnit`. |

---

## Arquitectura de la Solución (`LogisticaRuteo.sln`)

La solución se divide en **5 proyectos desacoplados**:

1. **`LogisticaRuteo.Domain`**: Entidades (`Cliente`, `Paquete`, `Pedido`, `NodoDistribucion`, `AristaVial`, `Vehiculo`, `RutaEntrega`, `PasoDijkstra`, `TrazaOperacion`), enumeraciones, excepciones personalizadas e interfaces TDA.
2. **`LogisticaRuteo.DataStructures`**: Implementaciones desde cero de estructuras lineales, no lineales, grafos ponderados, búsquedas y ordenamientos.
3. **`LogisticaRuteo.Services`**: Orquestación de negocio (`ServicioAlmacenDespacho`, `ServicioCatalogoIndexacion`, `ServicioRuteoLogistico`, `GeneradorDatosAleatorios`, `BenchmarkService`).
4. **`LogisticaRuteo.UI`**: Aplicación de escritorio Windows Forms (.NET 10) con 5 módulos visuales, renderizado GDI+ de la red logística y gráficas empíricas de rendimiento.
5. **`LogisticaRuteo.Tests`**: Pruebas unitarias y de integración automatizadas con `xUnit`.

---

## Requisitos, Compilación y Ejecución (.NET 10)

### Prerrequisitos
- **SDK de .NET 10.0** (`net10.0` y `net10.0-windows`)
- Sistema operativo Windows 10/11 (para el frontend Windows Forms)

### Comandos CLI

```powershell
# 1. Restaurar dependencias (solo xUnit / SDK)
dotnet restore LogisticaRuteo.sln

# 2. Compilar toda la solución
dotnet build LogisticaRuteo.sln

# 3. Ejecutar la suite completa de pruebas unitarias y de integración
dotnet test LogisticaRuteo.sln

# 4. Ejecutar la aplicación de escritorio Windows Forms
dotnet run --project LogisticaRuteo.UI/LogisticaRuteo.UI.csproj
```

---

## Documentación de Ingeniería de Software (`/docs`)

- [`docs/01_Gestion_y_Viabilidad.md`](docs/01_Gestion_y_Viabilidad.md): Estudio de viabilidad (técnica, operativa, económica, legal), análisis costo/beneficio, matriz cuantificada de riesgos y cronograma Gantt.
- [`docs/02_Requerimientos_y_UML.md`](docs/02_Requerimientos_y_UML.md): Requerimientos IEEE 830, historias de usuario, diagramas de casos de uso y diagrama de clases UML consistente con el código fuente.
- [`docs/03_Analisis_Estructuras_y_Pruebas.md`](docs/03_Analisis_Estructuras_y_Pruebas.md): Justificación de estructuras, complejidad formal $O$, trazas de algoritmos, matriz de pruebas, guion de video y referencias APA.
