using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Generador determinista de datos realistas para inicialización de demostración y
/// generación masiva de lotes aleatorios (10,000, 50,000 y 100,000 paquetes) para el banco de pruebas.
/// </summary>
public static class GeneradorDatosAleatorios
{
    private static readonly string[] DescripcionesMuestra =
    [
        "Electrónica de consumo",
        "Insumos médicos refrigerados",
        "Refacciones automotrices",
        "Documentación legal certificada",
        "Equipo de cómputo portátil",
        "Calzado y textil",
        "Herramienta industrial",
        "Libros y material académico"
    ];

    /// <summary>
    /// Carga un conjunto realista de almacenes, centros de acopio, domicilios (incluyendo un nodo aislado),
    /// flota vehicular, clientes y pedidos iniciales en el sistema.
    /// </summary>
    public static void CargarDatosDemostracion(
        ServicioAlmacenDespacho almacen,
        ServicioCatalogoIndexacion catalogo,
        ServicioRuteoLogistico ruteo)
    {
        ArgumentNullException.ThrowIfNull(almacen);
        ArgumentNullException.ThrowIfNull(catalogo);
        ArgumentNullException.ThrowIfNull(ruteo);

        // 1. Red Logística (10 nodos conectados + 1 nodo aislado para demostrar grafos no conexos)
        NodoDistribucion[] nodos =
        [
            new("ALM-CDMX", "Almacén Central CDMX", TipoNodo.AlmacenCentral, 0.14f, 0.52f, "Vallejo, CDMX"),
            new("ALM-GDL", "Almacén Regional Bajío", TipoNodo.AlmacenCentral, 0.14f, 0.18f, "Zona Industrial, GDL"),
            new("CEN-QRO", "Centro Acopio Querétaro", TipoNodo.CentroAcopio, 0.38f, 0.30f, "Parque Bernardo Quintana"),
            new("CEN-PUE", "Centro Acopio Puebla", TipoNodo.CentroAcopio, 0.42f, 0.72f, "Parque Finsa, Puebla"),
            new("CEN-SLP", "Centro Acopio San Luis", TipoNodo.CentroAcopio, 0.60f, 0.22f, "Zona Logística SLP"),
            new("CEN-TOL", "Centro Acopio Toluca", TipoNodo.CentroAcopio, 0.36f, 0.52f, "Corredor Lerma"),
            new("DOM-01", "Domicilio Norte Juriquilla", TipoNodo.DomicilioEntrega, 0.64f, 0.48f, "Av. Ciencias 402"),
            new("DOM-02", "Domicilio Centro Histórico", TipoNodo.DomicilioEntrega, 0.72f, 0.74f, "Calle 5 de Mayo 118"),
            new("DOM-03", "Domicilio Parque Tecnológico", TipoNodo.DomicilioEntrega, 0.86f, 0.32f, "Blvd. Innovación 900"),
            new("DOM-04", "Domicilio Zona Sur Residencial", TipoNodo.DomicilioEntrega, 0.88f, 0.62f, "Cto. Jardines 55"),
            new("DOM-AISL", "Zona Sierra (Sin Cobertura Vial)", TipoNodo.DomicilioEntrega, 0.86f, 0.88f, "Tramo bloqueado / No conexo")
        ];

        for (int i = 0; i < nodos.Length; i++)
            ruteo.AgregarNodo(nodos[i]);

        AristaVial[] aristas =
        [
            new("ALM-CDMX", "CEN-TOL", 62.0),
            new("ALM-CDMX", "CEN-QRO", 215.0),
            new("ALM-CDMX", "CEN-PUE", 132.0),
            new("ALM-GDL", "CEN-QRO", 280.0),
            new("ALM-GDL", "CEN-SLP", 340.0),
            new("CEN-TOL", "CEN-QRO", 185.0),
            new("CEN-TOL", "CEN-PUE", 170.0),
            new("CEN-QRO", "CEN-SLP", 205.0),
            new("CEN-QRO", "DOM-01", 95.0),
            new("CEN-PUE", "DOM-02", 88.0),
            new("CEN-PUE", "DOM-01", 210.0),
            new("CEN-SLP", "DOM-03", 120.0),
            new("DOM-01", "DOM-03", 110.0),
            new("DOM-01", "DOM-02", 92.0),
            new("DOM-02", "DOM-04", 78.0),
            new("DOM-03", "DOM-04", 105.0)
        ];

        for (int i = 0; i < aristas.Length; i++)
            ruteo.AgregarArista(aristas[i]);

        // 2. Flota Vehicular
        Vehiculo[] flota =
        [
            new("VEH-01", "LF-402-A", "Sprinter Express 3.5T", 120.0, 4.5),
            new("VEH-02", "LF-819-B", "Isuzu Elf 500", 350.0, 10.0),
            new("VEH-03", "LF-210-C", "Van Eléctrica Urbana", 80.0, 3.2),
            new("VEH-04", "LF-995-D", "Tractocamión Regional", 1500.0, 28.0)
        ];
        for (int i = 0; i < flota.Length; i++)
            almacen.RegistrarVehiculo(flota[i]);

        // 3. Clientes
        Cliente[] clientes =
        [
            new("CLI-001", "Comercializadora Azteca S.A.", "55-4100-2211", "logistica@azteca.mx", "Av. Reforma 222, CDMX"),
            new("CLI-002", "Laboratorios Biosalud", "442-310-8840", "envios@biosalud.mx", "Juriquilla, QRO"),
            new("CLI-003", "TecnoPartes del Bajío", "33-8920-1144", "ventas@tecnopartes.mx", "Zona Industrial, GDL"),
            new("CLI-004", "Editorial Horizonte", "222-450-7788", "despachos@horizonte.mx", "Centro, Puebla"),
            new("CLI-005", "Automotriz Potosina", "444-612-9030", "compras@autopotosi.mx", "Parque Tres Naciones, SLP")
        ];
        for (int i = 0; i < clientes.Length; i++)
            almacen.RegistrarCliente(clientes[i]);

        // 4. Paquetes y Pedidos iniciales (mezcla realista de Express y Estándar)
        (string pedidoId, string clienteId, string nombreCli, string guia, double peso, double vol, int cp, TipoServicio srv, int urg, string desc, string dest, bool encolar)[] semillas =
        [
            ("PED-1001", "CLI-002", "Laboratorios Biosalud", "GUIA-2026-0045", 12.5, 0.18, 76230, TipoServicio.Express, 5, "Insumos médicos refrigerados", "DOM-01", true),
            ("PED-1002", "CLI-001", "Comercializadora Azteca S.A.", "GUIA-2026-0012", 24.0, 0.35, 72000, TipoServicio.Estandar, 2, "Textil y calzado comercial", "DOM-02", true),
            ("PED-1003", "CLI-003", "TecnoPartes del Bajío", "GUIA-2026-0088", 8.2, 0.12, 78395, TipoServicio.Express, 4, "Servidores y tarjetas madre", "DOM-03", true),
            ("PED-1004", "CLI-004", "Editorial Horizonte", "GUIA-2026-0029", 35.0, 0.55, 72160, TipoServicio.Estandar, 1, "Cajas de libros universitarios", "DOM-02", true),
            ("PED-1005", "CLI-005", "Automotriz Potosina", "GUIA-2026-0061", 18.4, 0.28, 78420, TipoServicio.Express, 5, "Sensores críticos de planta", "DOM-03", true),
            ("PED-1006", "CLI-001", "Comercializadora Azteca S.A.", "GUIA-2026-0003", 14.0, 0.22, 76100, TipoServicio.Estandar, 3, "Mobiliario de oficina", "DOM-04", true),
            ("PED-1007", "CLI-002", "Laboratorios Biosalud", "GUIA-2026-0094", 6.5, 0.09, 76230, TipoServicio.Express, 3, "Reactivos de diagnóstico", "DOM-01", false),
            ("PED-1008", "CLI-004", "Editorial Horizonte", "GUIA-2026-0052", 21.8, 0.30, 72000, TipoServicio.Estandar, 2, "Material impreso institucional", "DOM-04", false),
            ("PED-1009", "CLI-003", "TecnoPartes del Bajío", "GUIA-2026-0077", 45.0, 0.80, 44940, TipoServicio.Express, 4, "Compresor neumático compacto", "DOM-03", false),
            ("PED-1010", "CLI-005", "Automotriz Potosina", "GUIA-2026-0033", 9.8, 0.15, 78000, TipoServicio.Estandar, 1, "Empaques y tornillería", "DOM-01", false)
        ];

        for (int i = 0; i < semillas.Length; i++)
        {
            var s = semillas[i];
            var paquete = new Paquete(s.guia, s.peso, s.vol, s.cp, s.srv, s.urg, s.desc, s.dest);
            catalogo.IndexarPaquete(paquete, lanzarSiDuplicado: false);

            var pedido = new Pedido(s.pedidoId, s.clienteId, s.nombreCli, paquete, "ALM-CDMX", s.dest);
            almacen.RegistrarPedidoEnRecepcion(pedido);
        }

        // Enviar los primeros 6 directamente a Cola de Prioridad para demostrar el despacho inmediato
        for (int i = 0; i < 6; i++)
            almacen.EncolarSiguienteDesdeBuffer();
    }

    /// <summary>
    /// Genera exactamente <paramref name="cantidad"/> paquetes aleatorios en un arreglo propio
    /// (por ejemplo 10,000, 50,000 o 100,000) con claves únicas aleatorizadas para evitar sesgos de inserción.
    /// </summary>
    public static Paquete[] GenerarLotePaquetes(int cantidad, int semilla = 2026)
    {
        if (cantidad < 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad));

        var rng = new Random(semilla);
        var paquetes = new Paquete[cantidad];
        var indicesMezclados = new int[cantidad];
        for (int i = 0; i < cantidad; i++)
            indicesMezclados[i] = i + 1;

        // Mezcla Fisher-Yates para claves de guía no ordenadas (ideal para ABB sin sesgo degenerado)
        for (int i = cantidad - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (indicesMezclados[i], indicesMezclados[j]) = (indicesMezclados[j], indicesMezclados[i]);
        }

        for (int i = 0; i < cantidad; i++)
        {
            string guia = $"BM-{indicesMezclados[i]:D7}";
            double peso = Math.Round(0.5 + rng.NextDouble() * 99.5, 2);
            double volumen = Math.Round(0.02 + rng.NextDouble() * 1.48, 3);
            int cp = rng.Next(10000, 99999);
            TipoServicio servicio = rng.NextDouble() < 0.35 ? TipoServicio.Express : TipoServicio.Estandar;
            int urgencia = rng.Next(1, 6);
            string desc = DescripcionesMuestra[rng.Next(DescripcionesMuestra.Length)];

            paquetes[i] = new Paquete(guia, peso, volumen, cp, servicio, urgencia, desc, "DOM-01");
        }

        return paquetes;
    }
}
