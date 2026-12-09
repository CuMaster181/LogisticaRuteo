using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Services.Comparadores;

/// <summary>
/// Comparadores de dominio para prioridad de despacho y ordenamiento masivo de lotes.
/// </summary>
public static class ComparadoresPaquetes
{
    /// <summary>
    /// Compara dos pedidos para la Cola de Prioridad (Min-Heap lógico donde menor valor = mayor prioridad).
    /// Prioriza: 1) Express sobre Estándar, 2) Mayor nivel de urgencia, 3) Menor fecha de registro (FIFO), 4) Menor peso.
    /// </summary>
    public static int CompararPrioridadDespacho(Pedido a, Pedido b)
    {
        if (ReferenceEquals(a, b)) return 0;

        // Express (2) debe salir antes que Estándar (1), por ello comparamos b contra a
        int cmpServicio = ((int)b.Paquete.Servicio).CompareTo((int)a.Paquete.Servicio);
        if (cmpServicio != 0)
            return cmpServicio;

        int cmpUrgencia = b.Paquete.NivelUrgencia.CompareTo(a.Paquete.NivelUrgencia);
        if (cmpUrgencia != 0)
            return cmpUrgencia;

        int cmpFecha = a.FechaCreacion.CompareTo(b.FechaCreacion);
        if (cmpFecha != 0)
            return cmpFecha;

        return a.Paquete.PesoKg.CompareTo(b.Paquete.PesoKg);
    }

    /// <summary>
    /// Devuelve un comparador para ordenamiento ascendente o por urgencia de paquetes.
    /// </summary>
    public static Comparison<Paquete> ObtenerComparadorOrdenamiento(CriterioOrdenamiento criterio)
    {
        return criterio switch
        {
            CriterioOrdenamiento.Peso => (a, b) =>
            {
                int cmp = a.PesoKg.CompareTo(b.PesoKg);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.NumeroGuia, b.NumeroGuia);
            },
            CriterioOrdenamiento.CodigoPostal => (a, b) =>
            {
                int cmp = a.CodigoPostal.CompareTo(b.CodigoPostal);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.NumeroGuia, b.NumeroGuia);
            },
            CriterioOrdenamiento.Urgencia => (a, b) =>
            {
                int cmp = b.PrioridadCompuesta.CompareTo(a.PrioridadCompuesta);
                return cmp != 0 ? cmp : a.PesoKg.CompareTo(b.PesoKg);
            },
            _ => throw new ArgumentOutOfRangeException(nameof(criterio))
        };
    }
}
