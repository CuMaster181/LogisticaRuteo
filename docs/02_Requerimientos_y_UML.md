# Bloque II: Especificación de Requerimientos (IEEE 830) y Modelado UML

**Proyecto:** Sistema de Gestión Logística y Ruteo Dinámico de Envíos  
**Asignatura:** Fundamentos / Ingeniería de Software (IFE-1015)  
**Responsables:** Integrante B (Requerimientos y Casos de Uso) & Integrante A (Modelado UML de Clases)

---

## 1. Catálogo de Requerimientos (Estándar IEEE 830)

### 1.1 Requerimientos Funcionales (RF)

| ID | Nombre | Descripción Detallada | Prioridad | Módulo |
| :--- | :--- | :--- | :---: | :---: |
| **RF-01** | Registro de Clientes y Pedidos | El sistema debe permitir registrar clientes y paquetes (número de guía, peso en kg, volumen en $\text{m}^3$, código postal, servicio Express/Estándar, urgencia 1–5 y destino) almacenando los pedidos en `BufferRecepcionPropio<Pedido>`. | Alta | Módulo 1 |
| **RF-02** | Monitoreo de Memoria del Buffer | El sistema debe mostrar en tiempo real cantidad de elementos, capacidad física asignada, factor de ocupación (%), memoria estimada en bytes y número de redimensionamientos del buffer. | Media | Módulo 1 |
| **RF-03** | Clasificación por Prioridad | El sistema debe transferir pedidos del buffer a `ColaPrioridadHeap<Pedido>`, ordenando automáticamente envíos *Express* sobre *Estándar*, y desempatando por urgencia, antigüedad y peso. | Alta | Módulo 2 |
| **RF-04** | Asignación de Carga a Flota | El sistema debe asignar el pedido más prioritario de la cola a un `Vehiculo` seleccionado, validando que no exceda su `CapacidadMaximaKg` ni `CapacidadMaximaM3` (lanzando `CapacidadVehiculoExcedidaException` en caso contrario). | Alta | Módulo 2 |
| **RF-05** | Auditoría y Reversión (Undo) | Toda operación de recepción, encolado, asignación o cambio de estado debe apilarse en `PilaEnlazada<TrazaOperacion>`, permitiendo revertir paso a paso la última operación y restaurar el estado previo. | Alta | Módulo 2 |
| **RF-06** | Indexación Dual (ABB y Hash) | El sistema debe indexar cada número de guía simultáneamente en `ArbolBinarioBusqueda<string, Paquete>` y `TablaHash<string, Paquete>`, soportando inserción, búsqueda y eliminación (incluyendo los 3 casos de eliminación en ABB). | Alta | Módulo 3 |
| **RF-07** | Comparativa de Búsqueda y Recorridos | El sistema debe medir y mostrar tiempos (ms y ticks) y comparaciones de Tabla Hash vs. ABB vs. Búsqueda Secuencial, además de desplegar recorridos InOrden, PreOrden y PostOrden del ABB y estadísticas de colisiones/rehashing. | Media | Módulo 3 |
| **RF-08** | Modelado de Red Logística | El sistema debe permitir visualizar y ampliar un `GrafoPonderado` con nodos tipificados (`AlmacenCentral`, `CentroAcopio`, `DomicilioEntrega`) y aristas viales con distancia (km), tiempo y costo, exportando su matriz de adyacencia. | Alta | Módulo 4 |
| **RF-09** | Ruteo Óptimo con Dijkstra | El sistema debe calcular la ruta mínima entre cualquier origen y destino mediante Dijkstra apoyado en `ColaPrioridadHeap`, registrando la traza iteración por iteración y manejando grafos no conexos sin colapsar. | Alta | Módulo 4 |
| **RF-10** | Hoja de Ruta Recursiva | El sistema debe reconstruir la secuencia exacta de nodos y tramos mediante una función puramente recursiva (`ReconstruirCaminoRecursivo`) para generar la Hoja de Ruta del Transportista. | Alta | Módulo 4 |
| **RF-11** | Ordenamiento Masivo Propio | El sistema debe ordenar lotes aleatorios de paquetes por Peso, Código Postal o Urgencia utilizando `QuickSortOrdenador<Paquete>` y `MergeSortOrdenador<Paquete>` implementados desde cero. | Alta | Módulo 5 |
| **RF-12** | Banco de Pruebas 10k–100k | El sistema debe generar lotes de 10,000, 50,000 y 100,000 registros aleatorios, medir tiempos de reloj y CPU de ordenamiento y búsqueda, y graficar curvas empíricas frente a curvas teóricas sin congelar la UI. | Alta | Módulo 5 |

### 1.2 Requerimientos No Funcionales (RNF)

| ID | Categoría | Especificación Verificable |
| :--- | :--- | :--- |
| **RNF-01** | Restricción Algorítmica | Prohibición absoluta de colecciones nativas de .NET (`List<T>`, `Stack<T>`, `Queue<T>`, `Dictionary<,>`, `HashSet<T>`, `PriorityQueue<,>`, `LINQ.OrderBy`) en estructuras y algoritmos propios. |
| **RNF-02** | Responsividad UI | Los procesos de benchmark (10k–100k) deben ejecutarse de forma asíncrona (`async/await`) manteniendo el hilo WinForms libre y respondiendo a eventos de cancelación en < 200 ms. |
| **RNF-03** | Rendimiento de Ruteo e Índice | Búsquedas en `TablaHash` en $O(1)$ promedio (< 1 ms para 100k registros) y ordenamiento de 100,000 paquetes con `QuickSort` en < 1 segundo en hardware estándar. |
| **RNF-04** | Robustez y Excepciones | Uso de excepciones tipadas (`EstructuraVaciaException`, `DesbordamientoEstructuraException`, `CapacidadVehiculoExcedidaException`, `ElementoDuplicadoException`) sin cierres inesperados de la aplicación. |
| **RNF-05** | Mantenibilidad (SOLID) | Separación estricta en 4 capas (`Domain`, `DataStructures`, `Services`, `UI`), inversión de dependencias mediante interfaces TDA y documentación XML (`/// <summary>`) en todos los miembros públicos. |
| **RNF-06** | Usabilidad Visual | Interfaz WinForms con `DoubleBuffered = true` en lienzos GDI+, paleta de alto contraste (Navy/Pizarra/Cian/Ámbar) y codificación visual de prioridades. |

---

## 2. Historias de Usuario (Agiles)

- **HU-01 (Recepción de Envíos):** *Como* operador de almacén, *quiero* registrar paquetes con su tipo de servicio y peso en un buffer controlado, *para* monitorear la memoria ocupada antes de clasificarlos.
- **HU-02 (Priorización Express):** *Como* coordinador de tráfico, *quiero* que los envíos Express escalen automáticamente al inicio de la cola de despacho, *para* cumplir los acuerdos de entrega urgente.
- **HU-03 (Control de Flota y Rollback):** *Como* jefe de despacho, *quiero* validar que la carga asignada no rebase la capacidad del vehículo y poder revertir mi última acción con un clic, *para* evitar sobrecargas y corregir errores operativos al instante.
- **HU-04 (Rastreo Instantáneo):** *Como* agente de servicio al cliente, *quiero* buscar una guía por ABB o Tabla Hash y verificar su tiempo de respuesta, *para* atender consultas de inventario en milisegundos.
- **HU-05 (Planeación de Ruta):** *Como* transportista, *quiero* visualizar el mapa de la red logística con la ruta mínima resaltada y una hoja de ruta tramo por tramo, *para* recorrer la menor distancia posible y detectar nodos sin conexión.
- **HU-06 (Auditoría de Escalabilidad):** *Como* arquitecto de software, *quiero* ejecutar un banco de pruebas de 10k, 50k y 100k paquetes con gráficas empíricas vs. teóricas, *para* demostrar la eficiencia $O(n \log n)$ y $O(1)$ de nuestras estructuras.

---

## 3. Casos de Uso y Especificación de Escenarios

```mermaid
flowchart LR
    Op(["Operador de Almacén"])
    Jefe(["Jefe de Despacho"])
    Transp(["Transportista"])
    Arq(["Arquitecto / QA"])

    subgraph Sistema["Sistema de Gestión Logística y Ruteo Dinámico"]
        UC1["CU-01: Registrar Cliente y Pedido en Buffer"]
        UC2["CU-02: Encolar por Prioridad Express/Estándar"]
        UC3["CU-03: Asignar Carga a Vehículo"]
        UC4["CU-04: Revertir Operación (Rollback LIFO)"]
        UC5["CU-05: Buscar y Comparar Guía (Hash/ABB/Sec)"]
        UC6["CU-06: Calcular Ruta Óptima (Dijkstra + Recursión)"]
        UC7["CU-07: Ejecutar Benchmark 10k-100k"]
    end

    Op --> UC1
    Op --> UC5
    Jefe --> UC2
    Jefe --> UC3
    Jefe --> UC4
    Transp --> UC6
    Arq --> UC5
    Arq --> UC7
```

### Especificación Formal de Escenarios Críticos

#### Escenario A: CU-03 y CU-04 — Asignación de Carga a Flota y Rollback
- **Actores:** Jefe de Despacho.
- **Precondiciones:** Existen pedidos en `ColaPrioridadHeap<Pedido>` y al menos un `Vehiculo` registrado.
- **Flujo Principal:**
  1. El usuario selecciona un vehículo de la flota y solicita asignar el siguiente pedido prioritario.
  2. `ServicioAlmacenDespacho` consulta la cima (`Cima()`) de `ColaPrioridadHeap` sin extraerlo aún.
  3. Valida peso y volumen mediante `Vehiculo.AsignarPedido(pedido)`.
  4. Desencola el pedido (`Desencolar()`), actualiza su estado a `AsignadoAVehiculo` y apila una `TrazaOperacion` en `PilaEnlazada`.
  5. Si el usuario presiona **Revertir (Undo)**, se ejecuta `PilaEnlazada.Desapilar()`, se retira el pedido del vehículo y se re-encola en `ColaPrioridadHeap`.
- **Flujos de Excepción:**
  - *E1 (Capacidad excedida):* Se lanza `CapacidadVehiculoExcedidaException`; el pedido **no se pierde** y permanece en la cima de la cola.
  - *E2 (Pila vacía al revertir):* `PilaEnlazada.Desapilar()` lanza `EstructuraVaciaException` y se informa al usuario sin alterar datos.

#### Escenario B: CU-06 — Cálculo de Ruta Óptima en Grafo Ponderado
- **Actores:** Transportista / Operador.
- **Precondiciones:** Red logística cargada en `GrafoPonderado` con nodos de origen y destino válidos.
- **Flujo Principal:**
  1. El usuario selecciona Nodo Origen y Nodo Destino.
  2. `ServicioRuteoLogistico.CalcularRutaOptima` ejecuta Dijkstra usando `ColaPrioridadHeap` como cola de mínimos, guardando cada iteración en `PasoDijkstra[]`.
  3. Invoca `ReconstruirCaminoRecursivo` desde el destino hacia el origen para formar la lista ordenada de paradas y la `HojaDeRutaTexto`.
  4. El lienzo GDI+ resalta los tramos óptimos y despliega la tabla de traza.
- **Flujo Alternativo (Grafo No Conexo):**
  - Si `distancias[idxDestino] == double.PositiveInfinity`, el servicio retorna `RutaEntrega` con `ExisteRuta = false`, conserva los pasos alcanzables registrados y muestra un aviso claro de componente desconectada.

---

## 4. Diagrama de Clases UML (Consistente con el Código C#)

```mermaid
classDiagram
    direction TB

    class IBufferRecepcion~T~ {
        <<interface>>
        +int Cantidad
        +int Capacidad
        +long MemoriaEstimadaBytes
        +Agregar(T elemento)
        +ExtraerPrimero() T
        +RemoverEn(int indice) T
        +ObtenerTodos() T[]
    }

    class IColaPrioridad~T~ {
        <<interface>>
        +int Cantidad
        +bool EstaVacia
        +Encolar(T elemento)
        +Desencolar() T
        +Cima() T
        +ObtenerVistaOrdenada() T[]
    }

    class IPila~T~ {
        <<interface>>
        +int Cantidad
        +int CapacidadMaxima
        +bool EstaVacia
        +Apilar(T elemento)
        +Desapilar() T
        +Cima() T
    }

    class IIndiceBusqueda~TKey, TValue~ {
        <<interface>>
        +int Cantidad
        +Insertar(TKey clave, TValue valor)
        +IntentarBuscar(TKey clave, out TValue valor, out int comparaciones) bool
        +Eliminar(TKey clave) bool
        +ContieneClave(TKey clave) bool
    }

    class IGrafoPonderado {
        <<interface>>
        +int CantidadNodos
        +int CantidadAristas
        +AgregarNodo(NodoDistribucion nodo)
        +AgregarArista(AristaVial arista)
        +EliminarNodo(string nodoId) bool
        +ObtenerAdyacentes(string nodoId) AristaVial[]
        +ObtenerMatrizAdyacencia(out string[] encabezados) double[,]
    }

    class IOrdenador~T~ {
        <<interface>>
        +string NombreAlgoritmo
        +string ComplejidadTeorica
        +Ordenar(T[] arreglo, Comparison~T~ comparador) long
    }

    class BufferRecepcionPropio~T~
    class ColaPrioridadHeap~T~
    class PilaEnlazada~T~
    class ArbolBinarioBusqueda~TKey, TValue~
    class TablaHash~TKey, TValue~
    class ListaEnlazadaPropia~T~
    class ArregloDinamicoPropio~T~
    class GrafoPonderado
    class QuickSortOrdenador~T~
    class MergeSortOrdenador~T~
    class InsertionSortOrdenador~T~

    IBufferRecepcion~T~ <|.. BufferRecepcionPropio~T~
    IColaPrioridad~T~ <|.. ColaPrioridadHeap~T~
    IPila~T~ <|.. PilaEnlazada~T~
    IIndiceBusqueda~TKey, TValue~ <|.. ArbolBinarioBusqueda~TKey, TValue~
    IIndiceBusqueda~TKey, TValue~ <|.. TablaHash~TKey, TValue~
    IGrafoPonderado <|.. GrafoPonderado
    IOrdenador~T~ <|.. QuickSortOrdenador~T~
    IOrdenador~T~ <|.. MergeSortOrdenador~T~
    IOrdenador~T~ <|.. InsertionSortOrdenador~T~

    TablaHash~TKey, TValue~ *-- ListaEnlazadaPropia~T~ : "cubetas encadenadas"
    GrafoPonderado *-- ArregloDinamicoPropio~T~ : "vértices"
    GrafoPonderado *-- ListaEnlazadaPropia~T~ : "listas de adyacencia"
    GrafoPonderado *-- TablaHash~TKey, TValue~ : "índice O(1) de nodos"

    class Paquete {
        +string NumeroGuia
        +double PesoKg
        +double VolumenM3
        +int CodigoPostal
        +TipoServicio Servicio
        +int NivelUrgencia
        +int PrioridadCompuesta
    }

    class Pedido {
        +string Id
        +string ClienteId
        +Paquete Paquete
        +EstadoPedido Estado
        +string NodoOrigenId
        +string NodoDestinoId
        +string? VehiculoAsignadoId
    }

    class Vehiculo {
        +string Id
        +string Placa
        +double CapacidadMaximaKg
        +double CapacidadMaximaM3
        +double CargaActualKg
        +double VolumenActualM3
        +AsignarPedido(Pedido pedido)
        +RetirarPedido(string pedidoId) bool
    }

    class NodoDistribucion {
        +string Id
        +string Nombre
        +TipoNodo Tipo
        +float PosX
        +float PosY
    }

    class AristaVial {
        +string OrigenId
        +string DestinoId
        +double DistanciaKm
        +double TiempoEstimadoMin
        +double CostoOperativo
        +bool Bidireccional
    }

    class TrazaOperacion {
        +string Id
        +TipoOperacionTraza TipoOperacion
        +string PedidoId
        +EstadoPedido EstadoAnterior
        +EstadoPedido EstadoNuevo
    }

    class ServicioAlmacenDespacho {
        +RegistrarPedidoEnRecepcion(Pedido)
        +EncolarSiguienteDesdeBuffer() Pedido
        +DespacharSiguienteAVehiculo(string vehiculoId) Pedido
        +RevertirUltimaOperacion() TrazaOperacion
    }

    class ServicioCatalogoIndexacion {
        +IndexarPaquete(Paquete)
        +EliminarPaquete(string guia) bool
        +CompararRendimientoBusqueda(string guia) ResultadoBusquedaComparativa
    }

    class ServicioRuteoLogistico {
        +CalcularRutaOptima(string origenId, string destinoId) RutaEntrega
        -ReconstruirCaminoRecursivo(...)
    }

    class BenchmarkService {
        +EjecutarBateriaCompletaAsync(...)
        +OrdenarLoteIndividual(...)
    }

    Pedido *-- Paquete
    Vehiculo o-- Pedido
    ServicioAlmacenDespacho --> IBufferRecepcion~T~
    ServicioAlmacenDespacho --> IColaPrioridad~T~
    ServicioAlmacenDespacho --> IPila~T~
    ServicioAlmacenDespacho --> Vehiculo
    ServicioAlmacenDespacho --> TrazaOperacion
    ServicioCatalogoIndexacion --> ArbolBinarioBusqueda~TKey, TValue~
    ServicioCatalogoIndexacion --> TablaHash~TKey, TValue~
    ServicioRuteoLogistico --> IGrafoPonderado
    ServicioRuteoLogistico ..> ColaPrioridadHeap~T~ : "Dijkstra min-heap"
    BenchmarkService ..> QuickSortOrdenador~T~
    BenchmarkService ..> MergeSortOrdenador~T~
    BenchmarkService ..> InsertionSortOrdenador~T~
```
