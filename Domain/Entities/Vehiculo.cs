using LogisticaRuteo.Domain.Exceptions;

namespace LogisticaRuteo.Domain.Entities;

/// <summary>
/// Representa una unidad vehicular de la flota con control explícito de capacidad en peso y volumen
/// gestionado mediante arreglo dinámico propio sin colecciones nativas.
/// </summary>
public sealed class Vehiculo
{
    private Pedido[] _pedidosAsignados;
    private int _cantidadPedidos;

    /// <summary>
    /// Identificador único del vehículo.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Placa de circulación.
    /// </summary>
    /// <summary>
    /// Almacén al que pertenece esta unidad. Cada almacén tiene sus propios vehículos independientes.
    /// </summary>
    public string AlmacenId { get; }

    public string Placa { get; set; }

    /// <summary>
    /// Modelo y tipo de unidad vehicular.
    /// </summary>
    public string Modelo { get; set; }

    /// <summary>
    /// Capacidad máxima de carga en kilogramos.
    /// </summary>
    public double CapacidadMaximaKg { get; }

    /// <summary>
    /// Capacidad volumétrica máxima en metros cúbicos.
    /// </summary>
    public double CapacidadMaximaM3 { get; }

    /// <summary>
    /// Peso acumulado actualmente asignado al vehículo.
    /// </summary>
    public double CargaActualKg { get; private set; }

    /// <summary>
    /// Volumen acumulado actualmente asignado al vehículo.
    /// </summary>
    public double VolumenActualM3 { get; private set; }

    /// <summary>
    /// Cantidad de pedidos actualmente cargados en la unidad.
    /// </summary>
    public int CantidadPedidos => _cantidadPedidos;

    /// <summary>
    /// Porcentaje de ocupación en peso (0 a 100).
    /// </summary>
    public double PorcentajeUsoPeso => CapacidadMaximaKg > 0
        ? Math.Min(100.0, (CargaActualKg / CapacidadMaximaKg) * 100.0)
        : 0.0;

    /// <summary>
    /// Porcentaje de ocupación volumétrica (0 a 100).
    /// </summary>
    public double PorcentajeUsoVolumen => CapacidadMaximaM3 > 0
        ? Math.Min(100.0, (VolumenActualM3 / CapacidadMaximaM3) * 100.0)
        : 0.0;

    /// <summary>
    /// Indica si la unidad está disponible para recibir carga adicional.
    /// </summary>
    public bool Disponible { get; set; } = true;

    /// <summary>
    /// Inicializa un vehículo con capacidades máximas validadas.
    /// </summary>
    public Vehiculo(string id, string placa, string modelo, double capacidadMaximaKg, double capacidadMaximaM3, string almacenId)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("El ID del vehículo es obligatorio.", nameof(id));
        if (string.IsNullOrWhiteSpace(almacenId))
            throw new ArgumentException("Todo vehículo debe pertenecer a un almacén.", nameof(almacenId));
        if (capacidadMaximaKg <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacidadMaximaKg), "La capacidad en kg debe ser positiva.");
        if (capacidadMaximaM3 <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacidadMaximaM3), "La capacidad en m³ debe ser positiva.");

        Id = id.Trim().ToUpperInvariant();
        AlmacenId = almacenId.Trim().ToUpperInvariant();
        Placa = placa?.Trim() ?? "SIN-PLACA";
        Modelo = modelo?.Trim() ?? "Unidad estándar";
        CapacidadMaximaKg = capacidadMaximaKg;
        CapacidadMaximaM3 = capacidadMaximaM3;
        _pedidosAsignados = new Pedido[8];
        _cantidadPedidos = 0;
    }

    /// <summary>
    /// Verifica si un paquete puede cargarse sin exceder peso ni volumen.
    /// </summary>
    public bool PuedeCargar(Paquete paquete)
    {
        if (paquete is null) return false;
        return (CargaActualKg + paquete.PesoKg <= CapacidadMaximaKg + 0.0001)
            && (VolumenActualM3 + paquete.VolumenM3 <= CapacidadMaximaM3 + 0.0001);
    }

    /// <summary>
    /// Asigna un pedido al vehículo validando restricciones físicas de capacidad.
    /// </summary>
    public void AsignarPedido(Pedido pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);

        if (CargaActualKg + pedido.Paquete.PesoKg > CapacidadMaximaKg + 0.0001)
        {
            throw new CapacidadVehiculoExcedidaException(
                Id,
                $"El paquete '{pedido.Paquete.NumeroGuia}' ({pedido.Paquete.PesoKg:F2} kg) excede la capacidad de peso disponible ({CapacidadMaximaKg - CargaActualKg:F2} kg) del vehículo {Id}.");
        }

        if (VolumenActualM3 + pedido.Paquete.VolumenM3 > CapacidadMaximaM3 + 0.0001)
        {
            throw new CapacidadVehiculoExcedidaException(
                Id,
                $"El paquete '{pedido.Paquete.NumeroGuia}' ({pedido.Paquete.VolumenM3:F3} m³) excede el volumen disponible ({CapacidadMaximaM3 - VolumenActualM3:F3} m³) del vehículo {Id}.");
        }

        if (_cantidadPedidos == _pedidosAsignados.Length)
        {
            var nuevoArreglo = new Pedido[_pedidosAsignados.Length * 2];
            for (int i = 0; i < _cantidadPedidos; i++)
                nuevoArreglo[i] = _pedidosAsignados[i];
            _pedidosAsignados = nuevoArreglo;
        }

        _pedidosAsignados[_cantidadPedidos++] = pedido;
        CargaActualKg = Math.Round(CargaActualKg + pedido.Paquete.PesoKg, 3);
        VolumenActualM3 = Math.Round(VolumenActualM3 + pedido.Paquete.VolumenM3, 4);
    }

    /// <summary>
    /// Retira un pedido previamente asignado (utilizado durante operaciones de reversión/rollback).
    /// </summary>
    public bool RetirarPedido(string pedidoId)
    {
        for (int i = 0; i < _cantidadPedidos; i++)
        {
            if (string.Equals(_pedidosAsignados[i].Id, pedidoId, StringComparison.OrdinalIgnoreCase))
            {
                Pedido retirado = _pedidosAsignados[i];
                for (int j = i; j < _cantidadPedidos - 1; j++)
                    _pedidosAsignados[j] = _pedidosAsignados[j + 1];
                _pedidosAsignados[--_cantidadPedidos] = null!;

                CargaActualKg = Math.Max(0, Math.Round(CargaActualKg - retirado.Paquete.PesoKg, 3));
                VolumenActualM3 = Math.Max(0, Math.Round(VolumenActualM3 - retirado.Paquete.VolumenM3, 4));
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Devuelve una copia en arreglo de los pedidos actualmente asignados al vehículo.
    /// </summary>
    public Pedido[] ObtenerPedidosAsignados()
    {
        var copia = new Pedido[_cantidadPedidos];
        for (int i = 0; i < _cantidadPedidos; i++)
            copia[i] = _pedidosAsignados[i];
        return copia;
    }

    /// <summary>
    /// Descripción resumida del estado de carga del vehículo.
    /// </summary>
    public override string ToString() =>
        $"{Id} · {AlmacenId} ({Modelo}) [{CargaActualKg:F1}/{CapacidadMaximaKg:F1} kg | {VolumenActualM3:F2}/{CapacidadMaximaM3:F2} m³]";
}
