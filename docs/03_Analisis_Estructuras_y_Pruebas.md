# Bloque III: Análisis de Estructuras de Datos, Complejidad y Matriz de Pruebas

**Proyecto:** Sistema de Gestión Logística y Ruteo Dinámico de Envíos  
**Asignatura:** Estructura de Datos (AED-1026) y Fundamentos / Ingeniería de Software (IFE-1015)  
**Responsables:** Integrante A (Complejidad, Grafos y Benchmark) & Integrante B (Estructuras Base, Indexación y QA)

---

## 1. Justificación Técnica y Gestión de Memoria Dinámica

Cada estructura de datos fue seleccionada por su ajuste matemático a la operación logística que resuelve y programada desde cero respetando la prohibición de colecciones nativas de .NET:

1. **Buffer de Recepción (`BufferRecepcionPropio<T>` sobre arreglo dinámico `T[]`):**
   - **Justificación:** Los paquetes llegan en ráfagas y se consumen principalmente en orden FIFO o por acceso indexado en tabla (`DataGridView`). Un arreglo contiguo ofrece localidad de caché superior frente a nodos dispersos y crecimiento geométrico controlado ($\times 2$), evitando realocaciones frecuentes.
   - **Consumo de Memoria Principal:** Para $C$ celdas reservadas en plataforma x64 (`IntPtr.Size = 8` bytes), el arreglo ocupa $24 + 8 \cdot C$ bytes de punteros contiguos más la sobrecarga por instancia referenciada ($\sim 64\text{ B}$ por objeto). Cuando el uso desciende a $\le 25\%$, se contrae a la mitad conservando la capacidad mínima inicial y evitando fugas lógicas mediante limpieza explícita de referencias (`default!`).
2. **Cola de Prioridad (`ColaPrioridadHeap<T>` mediante Montículo Binario sobre `T[]`):**
   - **Justificación:** A diferencia de una lista ordenada ($O(n)$ en inserción), un montículo binario completo implícito en arreglo elimina punteros padre/hijo (ahorrando 24 bytes por nodo) y garantiza extracción del paquete más prioritario (*Express* + urgencia) en $O(\log n)$ mediante `Flotar` (*SiftUp*) y `Hundir` (*SiftDown*).
3. **Pila de Auditoría (`PilaEnlazada<T>` mediante `NodoPila<T>`):**
   - **Justificación:** Para auditoría transaccional y reversión (*Undo / Rollback*) se requiere estricta disciplina LIFO. Al implementarse con nodos enlazados individuales, solo reserva memoria conforme crece la bitácora sin desperdiciar celdas vacías, liberando cada nodo (`nodoExtraido.Siguiente = null`) inmediatamente al desapilar. Incluye tope de capacidad (`CapacidaMaxima`) contra desbordamientos.
4. **Catálogo e Indexación Dual (`ArbolBinarioBusqueda<TKey, TValue>` y `TablaHash<TKey, TValue>`):**
   - **ABB:** Mantiene las guías ordenadas lexicográficamente permitiendo recorridos `InOrden` ordenados y consultas en $O(\log n)$ promedio. Su implementación iterativa en inserción, búsqueda, eliminación (los 3 casos clásicos) y recorridos elimina cualquier riesgo de `StackOverflowException`.
   - **Tabla Hash:** Proporciona recuperación en $O(1)$ promedio mediante función hash polinomial (base 31) combinada con dispersión multiplicativa áurea de Knuth ($2654435761$), resolución de colisiones por encadenamiento separado con `ListaEnlazadaPropia<T>`, factor de carga máximo $0.75$ y *rehashing* a números primos.
5. **Red Logística (`GrafoPonderado` con Listas de Adyacencia Propias):**
   - **Justificación:** Las redes viales de distribución son grafos dispersos ($|E| \ll |V|^2$). Usar `ListaEnlazadaPropia<AristaVial>` por vértice más una `TablaHash<string, int>` interna reduce el espacio a $\Theta(V + E)$ en lugar de $\Theta(V^2)$, permitiendo además exportar bajo demanda la matriz de adyacencia ponderada.
6. **Ordenamiento Masivo (`QuickSortOrdenador<T>`, `MergeSortOrdenador<T>`, `InsertionSortOrdenador<T>`):**
   - **QuickSort:** Usa partición de Hoare, selección de pivote por **mediana de tres** (evita degradación $O(n^2)$ ante lotes ordenados), corte local a inserción en subarreglos $< 16$ y recursión de cola acotada al subarreglo menor para garantizar profundidad máxima de pila $O(\log n)$ en 100,000 elementos.
   - **MergeSort:** Garantiza $O(n \log n)$ estricto en peor caso y estabilidad con un único búfer auxiliar $O(n)$.

---

## 2. Análisis Formal de Complejidad Temporal y Espacial

| Estructura / Algoritmo | Operación | Mejor Caso ($\Omega$) | Caso Promedio ($\Theta$) | Peor Caso ($O$) | Espacio Auxiliar |
| :--- | :--- | :---: | :---: | :---: | :---: |
| `BufferRecepcionPropio<T>` | `Agregar` | $O(1)$ | $O(1)$ amort. | $O(n)$ (redim.) | $O(n)$ |
| `BufferRecepcionPropio<T>` | `ExtraerPrimero` | $O(n)$ | $O(n)$ | $O(n)$ | $O(1)$ |
| `ColaPrioridadHeap<T>` | `Encolar` / `Desencolar` | $O(1)$ | $O(\log n)$ | $O(\log n)$ | $O(n)$ |
| `ColaPrioridadHeap<T>` | `Cima` | $O(1)$ | $O(1)$ | $O(1)$ | $O(1)$ |
| `PilaEnlazada<T>` | `Apilar` / `Desapilar` / `Cima` | $O(1)$ | $O(1)$ | $O(1)$ | $O(n)$ |
| `ArbolBinarioBusqueda` | `Insertar` / `Buscar` / `Eliminar` | $O(1)$ | $O(\log n)$ | $O(n)$ (degen.) | $O(n)$ |
| `ArbolBinarioBusqueda` | `RecorrerInOrden` | $O(n)$ | $O(n)$ | $O(n)$ | $O(h)$ |
| `TablaHash<TKey, TValue>` | `Insertar` / `Buscar` / `Eliminar` | $O(1)$ | $O(1)$ | $O(n)$ (colisión total) | $O(n + m)$ |
| `BusquedaSecuencial` | `IntentarBuscar` | $O(1)$ | $O(n)$ | $O(n)$ | $O(1)$ |
| `ServicioRuteoLogistico` | **Dijkstra** (`ColaPrioridadHeap`) | $O(V + E)$ | $O((V + E)\log V)$ | $O((V + E)\log V)$ | $O(V + E)$ |
| `ServicioRuteoLogistico` | `ReconstruirCaminoRecursivo` | $O(1)$ | $O(k)$ ($k \le V$) | $O(V)$ | $O(V)$ (pila) |
| `QuickSortOrdenador<T>` | `Ordenar` | $O(n \log n)$ | $O(n \log n)$ | $O(n^2)$ | $O(\log n)$ (pila) |
| `MergeSortOrdenador<T>` | `Ordenar` | $O(n \log n)$ | $O(n \log n)$ | $O(n \log n)$ | $O(n)$ |
| `InsertionSortOrdenador<T>` | `Ordenar` | $O(n)$ | $O(n^2)$ | $O(n^2)$ | $O(1)$ |

---

## 3. Trazas de Ejecución de Algoritmos Clave

### 3.1 Traza Paso a Paso de Dijkstra (Caso de Red Logística)
Sea el subgrafo con vértices `{A, B, C, D}` y aristas `{A-B:10, A-C:4, C-B:3, B-D:15, C-D:30}`, calculando la ruta óptima `A -> D`:

| Iteración | Nodo Extraído (Heap) | Distancia Acumulada | Visitados | Vector de Distancias $[A, B, C, D]$ | Predecesor Actualizado |
| :---: | :---: | :---: | :--- | :--- | :--- |
| 1 | `A` | $0.0$ | `A` | `[0, 10, 4, ∞]` | $B \leftarrow A$, $C \leftarrow A$ |
| 2 | `C` | $4.0$ | `A, C` | `[0, 7, 4, 34]` | $B \leftarrow C$ ($4+3 < 10$), $D \leftarrow C$ |
| 3 | `B` | $7.0$ | `A, C, B` | `[0, 7, 4, 22]` | $D \leftarrow B$ ($7+15 < 34$) |
| 4 | `D` | $22.0$ | `A, C, B, D` | `[0, 7, 4, 22]` | *Destino alcanzado* |

**Reconstrucción Recursiva (`ReconstruirCaminoRecursivo`):**
1. Llamada `Reconstruir(A, D)` $\to$ `pre[D] = B`
2. Llamada `Reconstruir(A, B)` $\to$ `pre[B] = C`
3. Llamada `Reconstruir(A, C)` $\to$ `pre[C] = A`
4. Caso base `Reconstruir(A, A)` $\to$ agrega `A`, retorna agregando `C`, `B`, `D` $\implies$ **`A -> C -> B -> D (22.0 km)`**.

---

## 4. Matriz de Casos de Prueba (Unitarios, Integración y Casos de Borde)

Suite ejecutada con **xUnit (`LogisticaRuteo.Tests`)** mediante `dotnet test LogisticaRuteo.sln --no-build`.

| ID | Caso de Prueba (Método xUnit) | Categoría | Entrada / Escenario de Borde | Resultado Esperado | Estado Observado |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **CP-01** | `PilaEnlazada_DesapilarYCimaEnPilaVacia_LanzaEstructuraVaciaYInvalidOperation` | Unitaria / Borde | `Desapilar()` y `Cima()` sobre pila vacía | Lanza `EstructuraVaciaException` (subclase de `InvalidOperationException`) | **APROBADA** |
| **CP-02** | `PilaEnlazada_SuperarCapacidadMaxima_LanzaDesbordamiento` | Unitaria / Borde | Apilar 3er elemento en pila de capacidad 2 | Lanza `DesbordamientoEstructuraException` | **APROBADA** |
| **CP-03** | `BufferRecepcionPropio_CrecimientoControladoYExcepcionesDeBorde` | Unitaria / Borde | Extracción en vacío, redimensionamiento 2$\to$4 y exceso sobre máx. 5 | Lanza excepciones de vacío/desbordamiento y reporta memoria > 0 | **APROBADA** |
| **CP-04** | `ColaPrioridadHeap_VaciaYDesbordamientoYPrioridadExpressSobreEstandar` | Unitaria / Borde | Heap vacío, tope 4 elementos, mezcla Express vs Estándar | Express sale antes que Estándar ordenado por urgencia | **APROBADA** |
| **CP-05** | `ColaPrioridadHeap_RedimensionamientoDinamicoConCienElementos` | Unitaria | Encolar 100 elementos en orden inverso con cap. inicial 4 | Redimensiona sin error y desencola de 1 a 100 | **APROBADA** |
| **CP-06** | `ArbolBinarioBusqueda_InsercionBusquedaYEliminacionTresCasos` | Unitaria / Borde | Eliminación de hoja (20), 1 hijo (60) y raíz con 2 hijos (50) | Mantiene invariante ABB e `InOrden` ordenado | **APROBADA** |
| **CP-07** | `TablaHash_ColisionesForzadasYRehashingDinamico` | Unitaria / Borde | Hash constante `k => 0` (colisiones forzadas) + 40 inserciones en cap. 5 | Resuelve todas las colisiones y ejecuta rehashing manteniendo carga $\le 0.75$ | **APROBADA** |
| **CP-08** | `BusquedaSecuencial_EncuentraYCuentaComparacionesExactas` | Unitaria | Búsqueda existente e inexistente en arreglo de 5 elementos | Conteo exacto (4 y 5 comparaciones) | **APROBADA** |
| **CP-09** | `Dijkstra_CalculaRutaOptimaYReconstruyeRecursivamente` | Unitaria | Grafo 4 nodos con camino indirecto más corto (`A->C->B->D = 22`) | Ruta exacta 22.0 km, traza y hoja de ruta | **APROBADA** |
| **CP-10** | `Dijkstra_GrafoNoConexo_RetornaRutaInexistenteSinColapsar` | Unitaria / Borde | Origen conectado hacia nodo aislado `ISLA` | `ExisteRuta = false`, distancia $\infty$, mensaje controlado | **APROBADA** |
| **CP-11** | `GrafoPonderado_MatrizAdyacenciaYEliminacionDeNodo` | Unitaria | Exportar matriz $3\times 3$ y eliminar nodo intermedio `N2` | Limpia aristas incidentes y actualiza matriz | **APROBADA** |
| **CP-12** | `QuickSortYMergeSort_CasosDeBordeY100MilElementos` | Unitaria / Estrés | Arreglos `[]`, `[42]`, repetidos y **100,000 paquetes aleatorios** | 100,000 elementos ordenados ascendentemente por peso | **APROBADA** |
| **CP-13** | `BenchmarkService_EjecutaBateria10k50k100kCorrectamente` | Integración / Estrés | Lotes de **10,000, 50,000 y 100,000** para QuickSort, MergeSort, InsertionSort y Búsquedas | 9 corridas de ordenamiento verificadas + 3 de búsqueda | **APROBADA** |
| **CP-14** | `FlujoCompleto_RecepcionColaVehiculoRollbackYRuteo` | Integración E2E | Recepción $\to$ Cola $\to$ Carga Vehículo $\to$ Exceso Capacidad $\to$ Rollback LIFO $\to$ Hash/ABB $\to$ Dijkstra | Flujo completo consistente y reversible sin pérdida de datos | **APROBADA** |

**Resumen de Ejecución Final:** `Pruebas totales: 14 | Correcto: 14 | Incorrecto: 0 | Tiempo total: 3.82 s`.

---

## 5. Guion para el Video Demostrativo en YouTube (Participación Equitativa)

**Requisitos de Grabación:** Toma continua, captura nítida de pantalla completa (1080p), cámara web activa en la **esquina inferior derecha** mostrando a ambos integrantes, enlace público. Duración sugerida: **8 a 10 minutos**.

1. **Introducción y Arquitectura (0:00 – 1:15) — Integrante A & B:**
   - Presentación institucional (TecNM, Informática III Semestre, materias AED-1026 e IFE-1015).
   - Visión general de la solución `LogisticaRuteo.sln` y regla de **Cero Cajas Negras**.
2. **Gestión de Ingeniería de Software (1:15 – 2:30) — Integrante A:**
   - Breve recorrido por `docs/01_Gestion_y_Viabilidad.md` (B/C = 3.42, matriz de riesgos y Gantt) y `docs/02_Requerimientos_y_UML.md` (diagrama de clases).
3. **Estructuras Lineales, Memoria Dinámica y Despacho (2:30 – 4:45) — Integrante B:**
   - Mostrar código de `BufferRecepcionPropio`, `ColaPrioridadHeap` y `PilaEnlazada` (explicando punteros de `NodoPila<T>` y crecimiento `2x` del arreglo).
   - Demostración en vivo en WinForms **Módulos 1 y 2**: registrar paquete Express, observar memoria del buffer, encolar en Heap, provocar validación de capacidad vehicular y ejecutar **Revertir Última Operación (Undo)**.
4. **Indexación No Lineal (ABB vs. Tabla Hash) (4:45 – 6:15) — Integrante B:**
   - Mostrar código de `TablaHash` (hash polinomial + encadenamiento) y `ArbolBinarioBusqueda` (3 casos de eliminación).
   - Demostración en **Módulo 3**: buscar una guía comparando ticks/ms de Hash vs ABB vs Secuencial y recorrer el árbol InOrden.
5. **Grafos, Dijkstra y Ordenamiento Masivo 100k (6:15 – 8:30) — Integrante A:**
   - Mostrar código de `GrafoPonderado` (listas de adyacencia), Dijkstra y `ReconstruirCaminoRecursivo`.
   - Demostración en **Módulo 4**: calcular ruta óptima en el lienzo GDI+, mostrar traza paso a paso y probar el nodo aislado `DOM-AISL` (grafo no conexo).
   - Demostración en **Módulo 5**: ejecutar benchmark asíncrono de 10k, 50k y 100k y explicar la gráfica GDI+ empírica vs teórica $O(n \log n)$ y $O(n^2)$.
6. **Pruebas Automatizadas y Conclusiones (8:30 – 9:30) — Ambos:**
   - Ejecutar `dotnet test` en terminal mostrando **14/14 pruebas aprobadas** y cierre conjunto.

---

## 6. Referencias Bibliográficas (Formato APA 7.ª Edición)

- Cormen, T. H., Leiserson, C. E., Rivest, R. L., & Stein, C. (2022). *Introduction to algorithms* (4.ª ed.). MIT Press.
- Joyanes Aguilar, L. (2020). *Estructuras de datos en C# y .NET* (2.ª ed.). McGraw-Hill Interamericana.
- Martin, R. C. (2017). *Clean architecture: A craftsman's guide to software structure and design*. Prentice Hall.
- Microsoft. (2025). *.NET 10 documentation and Windows Forms desktop guide*. Microsoft Learn. https://learn.microsoft.com/dotnet/
- Pressman, R. S., & Maxim, B. R. (2020). *Software engineering: A practitioner's approach* (9.ª ed.). McGraw-Hill Education.
- Sedgewick, R., & Wayne, K. (2011). *Algorithms* (4.ª ed.). Addison-Wesley Professional.
- Sommerville, I. (2016). *Software engineering* (10.ª ed.). Pearson.
