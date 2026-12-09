using System.Diagnostics;
using LogisticaRuteo.DataStructures.Busqueda;
using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.DataStructures.NoLineales;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Exceptions;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Servicio de catálogo e indexación de paquetería mediante Árbol Binario de Búsqueda (ABB),
/// Tabla de Dispersión (Hash) con encadenamiento separado y Búsqueda Secuencial para contraste empírico.
/// </summary>
public sealed class ServicioCatalogoIndexacion
{
    private readonly ArbolBinarioBusqueda<string, Paquete> _abb;
    private readonly TablaHash<string, Paquete> _tablaHash;
    private readonly ArregloDinamicoPropio<Paquete> _catalogoSecuencial;

    /// <summary>
    /// Total de paquetes actualmente indexados.
    /// </summary>
    public int TotalIndexados => _tablaHash.Cantidad;

    /// <summary>
    /// Inicializa las tres estructuras de almacenamiento paralelo.
    /// </summary>
    public ServicioCatalogoIndexacion(int capacidadHashInicial = 31)
    {
        _abb = new ArbolBinarioBusqueda<string, Paquete>();
        _tablaHash = new TablaHash<string, Paquete>(capacidadHashInicial);
        _catalogoSecuencial = new ArregloDinamicoPropio<Paquete>(32);
    }

    /// <summary>
    /// Indexa un paquete simultáneamente en el ABB, la Tabla Hash y la lista secuencial.
    /// </summary>
    public void IndexarPaquete(Paquete paquete, bool lanzarSiDuplicado = true)
    {
        ArgumentNullException.ThrowIfNull(paquete);
        string clave = paquete.NumeroGuia;

        if (_tablaHash.ContieneClave(clave))
        {
            if (lanzarSiDuplicado)
                throw new ElementoDuplicadoException(clave, $"La guía '{clave}' ya está indexada en el catálogo.");

            _abb.Insertar(clave, paquete);
            _tablaHash.Insertar(clave, paquete);
            int idx = _catalogoSecuencial.BuscarIndice(p => string.Equals(p.NumeroGuia, clave, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0) _catalogoSecuencial[idx] = paquete;
            return;
        }

        _abb.Insertar(clave, paquete);
        _tablaHash.Insertar(clave, paquete);
        _catalogoSecuencial.Agregar(paquete);
    }

    /// <summary>
    /// Elimina un paquete por número de guía de todas las estructuras de indexación.
    /// </summary>
    public bool EliminarPaquete(string numeroGuia)
    {
        if (string.IsNullOrWhiteSpace(numeroGuia))
            return false;

        string clave = numeroGuia.Trim().ToUpperInvariant();
        bool elimHash = _tablaHash.Eliminar(clave);
        bool elimAbb = _abb.Eliminar(clave);

        int idx = _catalogoSecuencial.BuscarIndice(p => string.Equals(p.NumeroGuia, clave, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            _catalogoSecuencial.RemoverEn(idx);

        return elimHash || elimAbb;
    }

    /// <summary>
    /// Busca directamente usando la Tabla Hash O(1) promedio.
    /// </summary>
    public Paquete? BuscarPorHash(string numeroGuia, out int comparaciones)
    {
        comparaciones = 0;
        if (string.IsNullOrWhiteSpace(numeroGuia))
            return null;

        _tablaHash.IntentarBuscar(numeroGuia.Trim().ToUpperInvariant(), out Paquete? encontrado, out comparaciones);
        return encontrado;
    }

    /// <summary>
    /// Busca directamente usando el Árbol Binario de Búsqueda O(log n) promedio.
    /// </summary>
    public Paquete? BuscarPorAbb(string numeroGuia, out int comparaciones)
    {
        comparaciones = 0;
        if (string.IsNullOrWhiteSpace(numeroGuia))
            return null;

        _abb.IntentarBuscar(numeroGuia.Trim().ToUpperInvariant(), out Paquete? encontrado, out comparaciones);
        return encontrado;
    }

    /// <summary>
    /// Ejecuta la búsqueda de la misma guía en Tabla Hash, ABB y Búsqueda Secuencial,
    /// cronometrando ticks de alta precisión y comparaciones efectuadas en cada estructura.
    /// </summary>
    public ResultadoBusquedaComparativa CompararRendimientoBusqueda(string numeroGuia)
    {
        if (string.IsNullOrWhiteSpace(numeroGuia))
            throw new ArgumentException("Debe proporcionar un número de guía válido.", nameof(numeroGuia));

        string clave = numeroGuia.Trim().ToUpperInvariant();

        // 1. Tabla Hash O(1) promedio
        var swHash = Stopwatch.StartNew();
        _tablaHash.IntentarBuscar(clave, out Paquete? resHash, out int cmpHash);
        swHash.Stop();

        // 2. Árbol Binario de Búsqueda O(log n) promedio
        var swAbb = Stopwatch.StartNew();
        _abb.IntentarBuscar(clave, out Paquete? resAbb, out int cmpAbb);
        swAbb.Stop();

        // 3. Búsqueda Secuencial O(n)
        var swSec = Stopwatch.StartNew();
        BusquedaSecuencial.IntentarBuscar(
            _catalogoSecuencial,
            p => string.Equals(p.NumeroGuia, clave, StringComparison.Ordinal),
            out Paquete? resSec,
            out int cmpSec);
        swSec.Stop();

        return new ResultadoBusquedaComparativa
        {
            NumeroGuia = clave,
            PaqueteEncontrado = resHash ?? resAbb ?? resSec,
            TiempoHashMs = swHash.Elapsed.TotalMilliseconds,
            TicksHash = swHash.ElapsedTicks,
            ComparacionesHash = cmpHash,
            TiempoAbbMs = swAbb.Elapsed.TotalMilliseconds,
            TicksAbb = swAbb.ElapsedTicks,
            ComparacionesAbb = cmpAbb,
            TiempoSecuencialMs = swSec.Elapsed.TotalMilliseconds,
            TicksSecuencial = swSec.ElapsedTicks,
            ComparacionesSecuencial = cmpSec
        };
    }

    /// <summary>
    /// Obtiene métricas de dispersión, factor de carga y colisiones de la Tabla Hash.
    /// </summary>
    public EstadisticasHash ObtenerEstadisticasHash() => _tablaHash.ObtenerEstadisticas();

    /// <summary>
    /// Devuelve la altura actual del Árbol Binario de Búsqueda.
    /// </summary>
    public int ObtenerAlturaAbb() => _abb.ObtenerAltura();

    /// <summary>
    /// Recorrido InOrden del ABB (ordenado alfabéticamente por número de guía).
    /// </summary>
    public Paquete[] ObtenerRecorridoInOrden() => _abb.RecorrerInOrden();

    /// <summary>
    /// Recorrido PreOrden del ABB.
    /// </summary>
    public Paquete[] ObtenerRecorridoPreOrden() => _abb.RecorrerPreOrden();

    /// <summary>
    /// Recorrido PostOrden del ABB.
    /// </summary>
    public Paquete[] ObtenerRecorridoPostOrden() => _abb.RecorrerPostOrden();

    /// <summary>
    /// Retorna todos los paquetes registrados en orden de inserción secuencial.
    /// </summary>
    public Paquete[] ObtenerTodos() => _catalogoSecuencial.ObtenerCopiaArreglo();
}
