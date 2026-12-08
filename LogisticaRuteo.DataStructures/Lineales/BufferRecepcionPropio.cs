using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.Lineales;

/// <summary>
/// Buffer de recepción implementado sobre arreglo dinámico propio con crecimiento controlado,
/// límite máximo configurable y telemetría explícita de memoria principal.
/// </summary>
public sealed class BufferRecepcionPropio<T> : IBufferRecepcion<T>
{
    private T[] _buffer;
    private int _cantidad;
    private readonly int _capacidadInicial;
    private readonly int _capacidadMaxima;

    /// <inheritdoc />
    public int Cantidad => _cantidad;

    /// <inheritdoc />
    public int Capacidad => _buffer.Length;

    /// <summary>
    /// Capacidad máxima permitida antes de lanzar excepción de desbordamiento.
    /// </summary>
    public int CapacidadMaxima => _capacidadMaxima;

    /// <summary>
    /// Número acumulado de expansiones/contracciones ejecutadas en memoria.
    /// </summary>
    public int TotalRedimensionamientos { get; private set; }

    /// <inheritdoc />
    public long MemoriaEstimadaBytes
    {
        get
        {
            // Cabecera del objeto + arreglo de referencias (IntPtr.Size por celda) + tamaño base estimado por entidad referenciada
            long bytesArreglo = 24L + (long)Capacidad * IntPtr.Size;
            long bytesReferenciasActivas = (long)_cantidad * 64L;
            return bytesArreglo + bytesReferenciasActivas;
        }
    }

    /// <summary>
    /// Inicializa el buffer con capacidad inicial y tope máximo controlado.
    /// </summary>
    public BufferRecepcionPropio(int capacidadInicial = 16, int capacidadMaxima = 50_000)
    {
        if (capacidadInicial < 1)
            throw new ArgumentOutOfRangeException(nameof(capacidadInicial), "La capacidad inicial debe ser positiva.");
        if (capacidadMaxima < capacidadInicial)
            throw new ArgumentOutOfRangeException(nameof(capacidadMaxima), "La capacidad máxima debe ser mayor o igual a la inicial.");

        _capacidadInicial = capacidadInicial;
        _capacidadMaxima = capacidadMaxima;
        _buffer = new T[capacidadInicial];
        _cantidad = 0;
    }

    /// <inheritdoc />
    public void Agregar(T elemento)
    {
        if (_cantidad >= _capacidadMaxima)
            throw new DesbordamientoEstructuraException(nameof(BufferRecepcionPropio<T>), _capacidadMaxima);

        if (_cantidad == _buffer.Length)
        {
            int nuevaCapacidad = Math.Min(_capacidadMaxima, _buffer.Length * 2);
            Redimensionar(nuevaCapacidad);
        }

        _buffer[_cantidad++] = elemento;
    }

    /// <inheritdoc />
    public T ExtraerPrimero()
    {
        if (_cantidad == 0)
            throw new EstructuraVaciaException(nameof(BufferRecepcionPropio<T>));

        return RemoverEn(0);
    }

    /// <inheritdoc />
    public T RemoverEn(int indice)
    {
        if (_cantidad == 0)
            throw new EstructuraVaciaException(nameof(BufferRecepcionPropio<T>));
        if (indice < 0 || indice >= _cantidad)
            throw new ArgumentOutOfRangeException(nameof(indice), $"Índice {indice} fuera de rango.");

        T elemento = _buffer[indice];
        for (int i = indice; i < _cantidad - 1; i++)
            _buffer[i] = _buffer[i + 1];

        _buffer[--_cantidad] = default!;

        if (_cantidad > 0 && _cantidad <= _buffer.Length / 4 && _buffer.Length / 2 >= _capacidadInicial)
            Redimensionar(_buffer.Length / 2);

        return elemento;
    }

    /// <inheritdoc />
    public T ObtenerEn(int indice)
    {
        if (indice < 0 || indice >= _cantidad)
            throw new ArgumentOutOfRangeException(nameof(indice), $"Índice {indice} fuera de rango.");
        return _buffer[indice];
    }

    /// <inheritdoc />
    public T[] ObtenerTodos()
    {
        var resultado = new T[_cantidad];
        for (int i = 0; i < _cantidad; i++)
            resultado[i] = _buffer[i];
        return resultado;
    }

    /// <inheritdoc />
    public void Limpiar()
    {
        for (int i = 0; i < _cantidad; i++)
            _buffer[i] = default!;
        _cantidad = 0;
        _buffer = new T[_capacidadInicial];
    }

    /// <summary>
    /// Genera un reporte estructurado de uso de memoria y capacidad para la UI y documentación.
    /// </summary>
    public EstadisticasBuffer ObtenerEstadisticas() => new()
    {
        Cantidad = _cantidad,
        CapacidadActual = Capacidad,
        CapacidadMaxima = _capacidadMaxima,
        FactorUsoPorcentaje = Capacidad > 0 ? Math.Round((double)_cantidad / Capacidad * 100.0, 2) : 0,
        MemoriaEstimadaBytes = MemoriaEstimadaBytes,
        TotalRedimensionamientos = TotalRedimensionamientos
    };

    private void Redimensionar(int nuevaCapacidad)
    {
        var nuevoBuffer = new T[nuevaCapacidad];
        for (int i = 0; i < _cantidad; i++)
            nuevoBuffer[i] = _buffer[i];
        _buffer = nuevoBuffer;
        TotalRedimensionamientos++;
    }
}
