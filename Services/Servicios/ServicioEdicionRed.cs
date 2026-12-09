using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Exceptions;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Operaciones de edición de la red que deben respetar la integridad de los paquetes asociados.
/// Eliminar un nodo nunca deja paquetes activos huérfanos: se bloquea si hay carga físicamente almacenada
/// en él, y los destinos se reasignan explícitamente a un nodo de reemplazo.
/// </summary>
public sealed class ServicioEdicionRed
{
    private readonly ServicioRuteoLogistico _ruteo;
    private readonly ServicioAlmacenDespacho _almacen;

    /// <summary>
    /// Inicializa el servicio de edición sobre la red y el almacén compartidos.
    /// </summary>
    public ServicioEdicionRed(ServicioRuteoLogistico ruteo, ServicioAlmacenDespacho almacen)
    {
        _ruteo = ruteo ?? throw new ArgumentNullException(nameof(ruteo));
        _almacen = almacen ?? throw new ArgumentNullException(nameof(almacen));
    }

    /// <summary>
    /// Elimina un nodo y sus aristas en cascada, aplicando las reglas de seguridad sobre los paquetes activos.
    /// </summary>
    /// <exception cref="NodoConPaquetesException">
    /// Si hay paquetes almacenados en el nodo (siempre bloquea), o si hay paquetes con destino en él
    /// y no se proporcionó <paramref name="nodoReemplazoId"/>.
    /// </exception>
    public ResultadoEliminacionNodo EliminarNodoSeguro(string nodoId, string? nodoReemplazoId = null)
    {
        if (string.IsNullOrWhiteSpace(nodoId))
            throw new ArgumentException("Debe indicar el nodo a eliminar.", nameof(nodoId));

        string id = nodoId.Trim().ToUpperInvariant();
        _ = _ruteo.ObtenerNodo(id) ?? throw new ElementoNoEncontradoException(id, $"El nodo '{id}' no existe en la red.");

        Pedido[] activos = _almacen.ObtenerPedidosActivos();
        int almacenados = 0;
        int conDestino = 0;
        for (int i = 0; i < activos.Length; i++)
        {
            if (string.Equals(activos[i].NodoOrigenId, id, StringComparison.OrdinalIgnoreCase))
                almacenados++;
            if (string.Equals(activos[i].NodoDestinoId, id, StringComparison.OrdinalIgnoreCase))
                conDestino++;
        }

        if (almacenados > 0)
        {
            throw new NodoConPaquetesException(
                id, almacenados, conDestino, requiereReemplazo: false,
                $"No se puede eliminar '{id}': {almacenados} paquete(s) activo(s) se encuentran físicamente en este nodo. " +
                "Despáchelos o reubíquelos antes de eliminarlo.");
        }

        string? reemplazo = null;
        if (conDestino > 0)
        {
            if (string.IsNullOrWhiteSpace(nodoReemplazoId))
            {
                throw new NodoConPaquetesException(
                    id, 0, conDestino, requiereReemplazo: true,
                    $"{conDestino} paquete(s) activo(s) tienen como destino '{id}'. Seleccione un nodo de reemplazo para reasignarlos.");
            }

            string idReemplazo = nodoReemplazoId.Trim().ToUpperInvariant();
            if (idReemplazo == id)
                throw new LogisticaException("El nodo de reemplazo no puede ser el mismo nodo que se elimina.");

            NodoDistribucion destino = _ruteo.ObtenerNodo(idReemplazo)
                ?? throw new ElementoNoEncontradoException(idReemplazo, $"El nodo de reemplazo '{idReemplazo}' no existe.");
            if (destino.Tipo == TipoNodo.Almacen)
                throw new LogisticaException("Los paquetes solo pueden reasignarse a Centros o Puntos de Recogida, no a otro almacén.");

            reemplazo = idReemplazo;
        }

        int aristasIncidentes = 0;
        AristaVial[] aristas = _ruteo.Grafo.ObtenerTodasLasAristas();
        for (int i = 0; i < aristas.Length; i++)
        {
            if (string.Equals(aristas[i].OrigenId, id, StringComparison.OrdinalIgnoreCase)
                || string.Equals(aristas[i].DestinoId, id, StringComparison.OrdinalIgnoreCase))
                aristasIncidentes++;
        }

        int reasignados = 0;
        if (reemplazo is not null)
        {
            for (int i = 0; i < activos.Length; i++)
            {
                if (!string.Equals(activos[i].NodoDestinoId, id, StringComparison.OrdinalIgnoreCase))
                    continue;
                activos[i].NodoDestinoId = reemplazo;
                reasignados++;
            }
        }

        _ruteo.EliminarNodo(id);

        return new ResultadoEliminacionNodo
        {
            NodoId = id,
            AristasEliminadas = aristasIncidentes,
            PaquetesReasignados = reasignados,
            NodoReemplazoId = reemplazo
        };
    }
}
