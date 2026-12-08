# Bloque I: Gestión de Proyectos, Estudio de Viabilidad y Análisis de Riesgos

**Proyecto:** Sistema de Gestión Logística y Ruteo Dinámico de Envíos  
**Asignatura:** Fundamentos / Ingeniería de Software (IFE-1015)  
**Responsable Principal:** Integrante A (Lead de Arquitectura, Algoritmos de Ruteo & Gestión)  
**Colaboración:** Integrante B (Levantamiento de Requerimientos y QA)

---

## 1. Estudio Integral de Viabilidad

### 1.1 Viabilidad Técnica
El sistema se construye sobre **C# 13 / .NET 10** y **Windows Forms (`net10.0-windows`)**, una plataforma madura, de alto rendimiento nativo en equipos Windows de escritorio (x64) y sin dependencia de servidores externos ni motores de base de datos licenciados para la operación en memoria.
- **Gestión de Memoria Dinámica:** Todas las estructuras críticas (`BufferRecepcionPropio<T>`, `ColaPrioridadHeap<T>`, `PilaEnlazada<T>`, `ArbolBinarioBusqueda<TKey, TValue>`, `TablaHash<TKey, TValue>`, `GrafoPonderado`) operan con control explícito de capacidad y redimensionamiento, soportando lotes de **100,000 paquetes** dentro de un consumo inferior a ~120 MB de RAM en equipos estándar (8 GB RAM, CPU x64 de 4 núcleos).
- **Renderizado Gráfico:** El motor **GDI+** integrado en .NET con `DoubleBuffered = true` permite dibujar la topología logística y las gráficas empíricas de complejidad sin requerir tarjetas gráficas dedicadas ni librerías propietarias de terceros.
- **Concurrencia Responsiva:** El banco de pruebas masivo se ejecuta mediante programación asíncrona (`Task.Run`, `IProgress<T>`, `CancellationToken`), evitando bloqueos del hilo de interfaz gráfica (UI Thread).

**Dictamen Técnico:** **100% Viable** con la infraestructura de cómputo disponible en el laboratorio del TecNM y en estaciones de trabajo logísticas convencionales.

### 1.2 Viabilidad Operativa
El diseño de la interfaz responde a un flujo operativo real de almacén y centro de distribución, organizado en 5 módulos secuenciales e intuitivos:
1. **Recepción y Alta:** Captura guiada de clientes, guías y paquetes con alertas visuales de validación.
2. **Despacho Priorizado:** Visibilidad inmediata de envíos *Express* sobre *Estándar*, barras de progreso de peso/volumen por vehículo y botón de **Reversión (Undo / Rollback)** ante errores de captura o asignación.
3. **Catálogo Instantáneo:** Búsqueda de guías en submilisegundos con comparativa transparente de rendimiento.
4. **Ruteo Visual:** Representación topológica clara (Almacén, Centro de Acopio, Domicilio) y generación automática de la **Hoja de Ruta del Transportista**.
5. **Auditoría de Rendimiento:** Banco de pruebas automatizado para validar escalabilidad operativa antes de picos de demanda (ej. *Buen Fin* o temporada decembrina).

**Dictamen Operativo:** **Viable.** Requiere una capacitación mínima de 2 horas para operadores de tráfico y almacén, reduciendo la curva de aprendizaje gracias a la codificación semántica por colores (Ámbar para Express, Cian para ruta óptima, Carmesí para alertas/desconexión).

### 1.3 Viabilidad Económica
Al desarrollarse internamente bajo el ecosistema gratuito y de código abierto **.NET 10 SDK** y **xUnit**, el proyecto elimina costos de licenciamiento comercial de software de ruteo o bases de datos propietarias, manteniendo una inversión inicial acotada a horas de ingeniería y equipamiento existente. El análisis financiero detallado se presenta en la Sección 2.

### 1.4 Viabilidad Legal y Normativa
- **Licenciamiento de Software:** .NET 10 y xUnit se distribuyen bajo licencias **MIT** y **Apache 2.0**, permitiendo uso académico, modificación y distribución comercial sin regalías.
- **Protección de Datos Personales:** El manejo de nombres, teléfonos y direcciones de clientes se apega a los principios de minimización y finalidad establecidos por la **Ley Federal de Protección de Datos Personales en Posesión de los Particulares (LFPDPPP)** en México.
- **Trazabilidad Fiscal y Operativa:** Cada movimiento de guía genera un registro inmutable en `PilaEnlazada<TrazaOperacion>`, facilitando auditorías internas ante pérdidas o reclamos de envío.

---

## 2. Análisis Costo / Beneficio (Horizonte a 12 Meses)

Se toma como referencia una pyme regional de paquetería con 1 almacén central, 4 unidades de reparto y ~350 envíos diarios que actualmente realiza el despacho y planeación de rutas de manera semimanual (hojas de cálculo).

### 2.1 Estructura de Costos Estimados (MXN)

| Concepto | Tipo | Detalle de Cálculo | Monto (MXN) |
| :--- | :--- | :--- | ---: |
| Desarrollo de Software (Fase 1–7) | CAPEX | 160 horas-ingeniero (2 integrantes × 80 h @ \$180/h) | \$28,800.00 |
| Licenciamiento IDE / SDK / xUnit | CAPEX | .NET 10 SDK, VS Code / Community, Git (Open Source) | \$0.00 |
| Capacitación Operativa Inicial | CAPEX | 4 operadores × 3 horas + manual técnico | \$2,400.00 |
| Mantenimiento Preventivo y Soporte Anual | OPEX | 2 horas/mes × 12 meses @ \$200/h | \$4,800.00 |
| **Costo Total del Proyecto (Año 1)** | **TOTAL** | **CAPEX (\$31,200) + OPEX (\$4,800)** | **\$36,000.00** |

### 2.2 Estructura de Beneficios Cuantificados (Año 1, MXN)

| Concepto de Beneficio | Supuesto Cuantitativo Conservador | Ahorro Anual (MXN) |
| :--- | :--- | ---: |
| Ahorro de combustible por rutas óptimas (Dijkstra) | Reducción de 8% en km recorridos (4 unidades × 18 km/día × 260 días × \$3.20/km) | \$59,904.00 |
| Reducción de horas-hombre en clasificación y búsqueda | Ahorro de 1.5 h/día en despacho y rastreo de guías (260 días × \$85/h) | \$33,150.00 |
| Disminución de penalizaciones por retrasos *Express* | Reducción de 4 incidentes/mes evitados por Heap prioritario (48 × \$450) | \$21,600.00 |
| Eliminación de mermas por errores de asignación (Rollback) | Corrección inmediata sin cancelación física (24 casos/año × \$350) | \$8,400.00 |
| **Beneficio Bruto Total (Año 1)** | | **\$123,054.00** |

### 2.3 Indicadores Financieros

$$\text{Beneficio Neto (Año 1)} = \$123,054.00 - \$36,000.00 = \mathbf{\$87,054.00\text{ MXN}}$$

$$\text{Relación Beneficio / Costo (B/C)} = \frac{\$123,054.00}{\$36,000.00} = \mathbf{3.42}$$

$$\text{Retorno sobre la Inversión (ROI)} = \frac{\$87,054.00}{\$36,000.00} \times 100\% = \mathbf{241.8\%}$$

$$\text{Periodo de Recuperación (Payback)} = \frac{\$36,000.00}{\$123,054.00 / 12\text{ meses}} \approx \mathbf{3.51\text{ meses}}$$

Un índice **B/C de 3.42** (> 1.0) y un retorno de inversión en **3.5 meses** confirman que el sistema es altamente rentable.

---

## 3. Matriz de Gestión de Riesgos Cuantificada

**Escala de Probabilidad ($P$):** 1 (Muy Baja) a 5 (Casi Segura) · **Escala de Impacto ($I$):** 1 (Despreciable) a 5 (Catastrófico)  
**Severidad ($S = P \times I$):** Crítico (15–25) · Alto (10–14) · Medio (5–9) · Bajo (1–4)

| ID | Categoría | Descripción del Riesgo | $P$ | $I$ | $S$ | Nivel | Plan de Mitigación (Preventivo) | Plan de Contingencia (Correctivo) |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: | :--- | :--- |
| **R-01** | Tecnológico | Uso involuntario de colecciones nativas (cajas negras) en el núcleo de estructuras. | 2 | 5 | **10** | **Alto** | Revisión estricta de `using` en `DataStructures` y auditoría de código cruzada entre Integrante A y B. | Reemplazo inmediato por `ArregloDinamicoPropio<T>` o `ListaEnlazadaPropia<T>`. |
| **R-02** | Tecnológico | Degradación de `QuickSort` a $O(n^2)$ o `StackOverflowException` en lotes de 100,000 registros. | 3 | 5 | **15** | **Crítico** | Selección de pivote por mediana de tres, partición de Hoare y recursión de cola acotada a $O(\log n)$ en pila. | Conmutar dinámicamente a `MergeSortOrdenador<T>` con complejidad garantizada $O(n \log n)$. |
| **R-03** | Tecnológico | Congelamiento del hilo UI en WinForms durante el benchmark de 100,000 elementos. | 3 | 4 | **12** | **Alto** | Ejecución mediante `async/await` + `Task.Run` con reporte de avance vía `IProgress<ProgresoBenchmark>`. | Activar botón de cancelación (`CancellationToken`) y reducir muestra cuadrática controlada. |
| **R-04** | Tecnológico | Desbordamiento de pila en `ArbolBinarioBusqueda` al insertar claves secuenciales ordenadas. | 3 | 4 | **12** | **Alto** | Implementación iterativa de `Insertar`, `IntentarBuscar`, `Eliminar` y recorridos con `PilaEnlazada` explícita. | Reconstruir árbol con inserción balanceada por mediana o usar `TablaHash` como índice primario. |
| **R-05** | Operativo | Colapso o excepción no controlada en Dijkstra ante grafos no conexos o nodos aislados. | 3 | 4 | **12** | **Alto** | Validación explícita de distancia `double.PositiveInfinity` y pruebas automatizadas de grafos desconectados. | Retornar `RutaEntrega` controlada con `ExisteRuta = false` y mostrar alerta diagnóstica en UI. |
| **R-06** | Operativo | Sobrecarga física de peso o volumen en vehículos al despachar envíos Express en cadena. | 4 | 3 | **12** | **Alto** | Validación previa `Cima()` antes de `Desencolar()` en `ServicioAlmacenDespacho` y barras de capacidad en vivo. | Capturar `CapacidadVehiculoExcedidaException`, mantener pedido en cola y sugerir otro vehículo. |
| **R-07** | Operativo | Errores humanos en clasificación/asignación que alteren el inventario en memoria. | 4 | 3 | **12** | **Alto** | Registro obligatorio de cada transición en `PilaEnlazada<TrazaOperacion>`. | Ejecutar botón **"Revertir Última Operación (Undo)"** para restaurar estado exacto y carga vehicular. |
| **R-08** | Gestión | Desbalance en commits de GitHub o retrasos en integración de módulos entre integrantes. | 2 | 4 | **8** | **Medio** | Contratos TDA definidos en Fase 2 (`LogisticaRuteo.Domain`) y commits por fase asignada. | Reasignación temporal de tareas en revisión diaria y uso de pruebas de integración xUnit. |

---

## 4. Cronograma de Actividades (Diagrama de Gantt y Trazabilidad)

```mermaid
gantt
    title Cronograma de Desarrollo - Sistema de Gestión Logística (7 Fases)
    dateFormat  YYYY-MM-DD
    axisFormat  %d/%m

    section Fase 1: Viabilidad y Requisitos
    Viabilidad, Costo/Beneficio, Riesgos y Gantt (Int. A) :f1a, 2026-09-01, 5d
    Catálogo IEEE 830 y Casos de Uso (Int. B)             :f1b, 2026-09-01, 5d

    section Fase 2: Arquitectura y TDAs Base
    Diagrama UML y TDAs Red/Flota (Int. A)                :f2a, after f1a, 5d
    TDAs Paquetes/Clientes y Buffer Memoria (Int. B)      :f2b, after f1b, 5d

    section Fase 3: Despacho y Auditoría
    ColaPrioridadHeap y PilaEnlazada (Int. B)             :f3b, after f2b, 6d
    Integración Carga Flota y Rollback (Int. A)           :f3a, after f3b, 4d

    section Fase 4: Catálogo e Indexación
    ABB y TablaHash con Colisiones (Int. B)               :f4b, after f3b, 6d
    Contraste Rendimiento vs Secuencial (Int. A)          :f4a, after f4b, 3d

    section Fase 5: Red Logística y Ruteo
    GrafoPonderado y Algoritmo Dijkstra (Int. A)          :f5a, after f3a, 6d
    Reconstrucción Recursiva Hoja de Ruta (Int. B)        :f5b, after f5a, 4d

    section Fase 6: Ordenamiento y Benchmark
    QuickSort y MergeSort Propios (Int. A y B)            :f6ab, after f4a, 4d
    Banco de Pruebas 10k-100k y Gráficas GDI+ (Int. A)    :f6a, after f6ab, 5d

    section Fase 7: Pruebas, SOLID y Cierre
    Suite xUnit y Casos de Borde (Int. B)                 :f7b, after f5b, 5d
    Refactorización SOLID, XML Docs y PDF (Int. A)        :f7a, after f6a, 4d
```

### Tabla de Trazabilidad por Fases

| Fase | Objetivo Principal | Actividades Integrante A | Actividades Integrante B | Entregable Verificable |
| :--- | :--- | :--- | :--- | :--- |
| **Fase 1** | Viabilidad, Requisitos y Gestión | Viabilidad (técnica, operativa, económica, legal), B/C, riesgos y Gantt. | Catálogo IEEE 830 de RF/RNF y especificación de casos de uso. | `docs/01_Gestion_y_Viabilidad.md` y sección de requisitos. |
| **Fase 2** | Arquitectura y TDAs Base | UML de clases, `NodoDistribucion`, `AristaVial`, `Vehiculo`, interfaces TDA. | `Cliente`, `Paquete`, `Pedido`, `ArregloDinamicoPropio`, `BufferRecepcionPropio`. | Proyectos `Domain` y base de `DataStructures`. |
| **Fase 3** | Despacho y Auditoría Lineal | Integración de despacho a flota validando peso/volumen y UI Módulo 2. | `ColaPrioridadHeap` (Binary Heap) y `PilaEnlazada` (Undo/Rollback). | `ServicioAlmacenDespacho` y Módulos 1–2 en WinForms. |
| **Fase 4** | Catálogo e Indexación | Pruebas comparativas de ticks/ms contra `BusquedaSecuencial`. | `ArbolBinarioBusqueda` (3 casos eliminación) y `TablaHash` con rehashing. | `ServicioCatalogoIndexacion` y Módulo 3 en WinForms. |
| **Fase 5** | Red Logística y Ruteo | `GrafoPonderado` (listas + matriz adyacencia), Dijkstra y lienzo GDI+. | Función `ReconstruirCaminoRecursivo` y Hoja de Ruta del transportista. | `ServicioRuteoLogistico` y Módulo 4 en WinForms. |
| **Fase 6** | Ordenamiento y Benchmark | `QuickSortOrdenador`, `BenchmarkService` (10k–100k) y gráficas GDI+. | `MergeSortOrdenador`, `InsertionSortOrdenador` y validadores de orden. | Módulo 5 asíncrono con curvas empíricas vs teóricas. |
| **Fase 7** | Pruebas, SOLID y Cierre | Refactorización SOLID, documentación XML, `README.md` y empaquetado PDF. | Suite completa `xUnit` (unitarias, integración y edge cases). | Repositorio compilable (0 errores) y reporte técnico final. |
