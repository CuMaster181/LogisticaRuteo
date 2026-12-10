using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Generador determinista de datos para la demostración (red de 4 niveles con varios almacenes)
/// y para lotes masivos aleatorios (10,000, 50,000 y 100,000 paquetes) del banco de pruebas.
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
    /// Carga la red de demostración de 4 niveles (Almacén → Clasificación → Distribución → Punto de Recogida),
    /// la flota, los clientes y pedidos repartidos entre almacenes distintos.
    /// </summary>
    public static void CargarDatosDemostracion(
        ServicioAlmacenDespacho almacen,
        ServicioCatalogoIndexacion catalogo,
        ServicioRuteoLogistico ruteo)
    {
        ArgumentNullException.ThrowIfNull(almacen);
        ArgumentNullException.ThrowIfNull(catalogo);
        ArgumentNullException.ThrowIfNull(ruteo);

        // 1. Red logística: 2 almacenes, 2 centros de clasificación (el más cercano a cada almacén),
        //    4 centros de distribución, 4 puntos de recogida y 1 nodo aislado (grafo no conexo).
        NodoDistribucion[] nodos =
        [
            new("ALM-CDMX", "Almacén Central CDMX", TipoNodo.Almacen, 0.10f, 0.50f, "Vallejo, CDMX"),
            new("ALM-GDL", "Almacén Regional Bajío", TipoNodo.Almacen, 0.10f, 0.20f, "Zona Industrial, GDL"),
            new("CLA-CDMX", "Clasificación Norte CDMX", TipoNodo.CentroClasificacion, 0.22f, 0.44f, "Anexo al almacén CDMX"),
            new("CLA-GDL", "Clasificación Bajío", TipoNodo.CentroClasificacion, 0.22f, 0.24f, "Anexo al almacén GDL"),
            new("CD-TOL", "Centro Distribución Toluca", TipoNodo.CentroDistribucion, 0.40f, 0.50f, "Corredor Lerma"),
            new("CD-QRO", "Centro Distribución Querétaro", TipoNodo.CentroDistribucion, 0.44f, 0.30f, "Parque Bernardo Quintana"),
            new("CD-PUE", "Centro Distribución Puebla", TipoNodo.CentroDistribucion, 0.46f, 0.72f, "Parque Finsa, Puebla"),
            new("CD-SLP", "Centro Distribución San Luis", TipoNodo.CentroDistribucion, 0.62f, 0.18f, "Zona Logística SLP"),
            new("PR-01", "Punto Recogida Juriquilla", TipoNodo.PuntoRecogida, 0.70f, 0.44f, "Av. Ciencias 402"),
            new("PR-02", "Punto Recogida Centro Histórico", TipoNodo.PuntoRecogida, 0.74f, 0.74f, "Calle 5 de Mayo 118"),
            new("PR-03", "Punto Recogida Parque Tecnológico", TipoNodo.PuntoRecogida, 0.88f, 0.30f, "Blvd. Innovación 900"),
            new("PR-04", "Punto Recogida Zona Sur", TipoNodo.PuntoRecogida, 0.88f, 0.60f, "Cto. Jardines 55"),
            new("PR-AISL", "Zona Sierra (Sin Cobertura Vial)", TipoNodo.PuntoRecogida, 0.90f, 0.90f, "Tramo bloqueado / No conexo")
        ];

        for (int i = 0; i < nodos.Length; i++)
            ruteo.AgregarNodo(nodos[i]);

        AristaVial[] aristas =
        [
            new("ALM-CDMX", "CLA-CDMX", 12.0),
            new("ALM-GDL", "CLA-GDL", 10.0),
            new("CLA-CDMX", "CD-TOL", 62.0),
            new("CLA-CDMX", "CD-PUE", 128.0),
            new("CLA-GDL", "CD-QRO", 215.0),
            new("CLA-GDL", "CD-SLP", 240.0),
            new("CD-TOL", "CD-QRO", 185.0),
            new("CD-TOL", "CD-PUE", 170.0),
            new("CD-QRO", "CD-SLP", 205.0),
            new("CD-QRO", "PR-01", 95.0),
            new("CD-PUE", "PR-02", 88.0),
            new("CD-PUE", "PR-01", 210.0),
            new("CD-SLP", "PR-03", 120.0),
            new("PR-01", "PR-03", 110.0),
            new("PR-01", "PR-02", 92.0),
            new("PR-02", "PR-04", 78.0),
            new("PR-03", "PR-04", 105.0)
        ];

        for (int i = 0; i < aristas.Length; i++)
            ruteo.AgregarArista(aristas[i]);

        // 2. Flota vehicular: cada almacén tiene sus propios 4 camiones (objetos independientes)
        string[] almacenes = ["ALM-CDMX", "ALM-GDL"];
        string prefijo = "CDMX";
        for (int a = 0; a < almacenes.Length; a++)
        {
            if (a == 1)
                prefijo = "GDL";
            Vehiculo[] flota =
            [
                new($"VEH-{prefijo}-01", $"{prefijo}-LF-402-A", "Sprinter Express 3.5T", 120.0, 4.5, almacenes[a]),
                new($"VEH-{prefijo}-02", $"{prefijo}-LF-819-B", "Isuzu Elf 500", 350.0, 10.0, almacenes[a]),
                new($"VEH-{prefijo}-03", $"{prefijo}-LF-210-C", "Van Eléctrica Urbana", 80.0, 3.2, almacenes[a]),
                new($"VEH-{prefijo}-04", $"{prefijo}-LF-995-D", "Tractocamión Regional", 1500.0, 28.0, almacenes[a])
            ];
            for (int i = 0; i < flota.Length; i++)
                almacen.RegistrarVehiculo(flota[i]);
        }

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

        // 4. Pedidos: cada paquete reside en su almacén de origen (mezcla CDMX y GDL)
        (string pedidoId, string clienteId, string nombreCli, string guia, double peso, double vol, int cp,
         TipoServicio srv, int urg, string desc, string almacenOrigen, string destino)[] semillas =
        [
            ("PED-1001", "CLI-002", "Laboratorios Biosalud", "GUIA-2026-0045", 12.5, 0.18, 76230, TipoServicio.Express, 5, "Insumos médicos refrigerados", "ALM-CDMX", "PR-01"),
            ("PED-1002", "CLI-001", "Comercializadora Azteca S.A.", "GUIA-2026-0012", 24.0, 0.35, 72000, TipoServicio.Estandar, 2, "Textil y calzado comercial", "ALM-CDMX", "CD-TOL"),
            ("PED-1003", "CLI-003", "TecnoPartes del Bajío", "GUIA-2026-0088", 8.2, 0.12, 78395, TipoServicio.Express, 4, "Servidores y tarjetas madre", "ALM-GDL", "PR-01"),
            ("PED-1004", "CLI-004", "Editorial Horizonte", "GUIA-2026-0029", 35.0, 0.55, 72160, TipoServicio.Estandar, 1, "Cajas de libros universitarios", "ALM-CDMX", "PR-02"),
            ("PED-1005", "CLI-005", "Automotriz Potosina", "GUIA-2026-0061", 18.4, 0.28, 78420, TipoServicio.Express, 5, "Sensores críticos de planta", "ALM-GDL", "CD-SLP"),
            ("PED-1006", "CLI-001", "Comercializadora Azteca S.A.", "GUIA-2026-0003", 14.0, 0.22, 76100, TipoServicio.Estandar, 3, "Mobiliario de oficina", "ALM-CDMX", "PR-01"),
            ("PED-1007", "CLI-002", "Laboratorios Biosalud", "GUIA-2026-0094", 6.5, 0.09, 76230, TipoServicio.Express, 3, "Reactivos de diagnóstico", "ALM-CDMX", "PR-03"),
            ("PED-1008", "CLI-004", "Editorial Horizonte", "GUIA-2026-0052", 21.8, 0.30, 72000, TipoServicio.Estandar, 2, "Material impreso institucional", "ALM-GDL", "PR-04"),
            ("PED-1009", "CLI-003", "TecnoPartes del Bajío", "GUIA-2026-0077", 45.0, 0.80, 44940, TipoServicio.Express, 4, "Compresor neumático compacto", "ALM-CDMX", "CD-QRO"),
            ("PED-1010", "CLI-005", "Automotriz Potosina", "GUIA-2026-0033", 9.8, 0.15, 78000, TipoServicio.Estandar, 1, "Empaques y tornillería", "ALM-CDMX", "PR-01")
        ];

        for (int i = 0; i < semillas.Length; i++)
        {
            var s = semillas[i];
            var paquete = new Paquete(s.guia, s.peso, s.vol, s.cp, s.srv, s.urg, s.desc, s.almacenOrigen, s.destino);
            catalogo.IndexarPaquete(paquete, lanzarSiDuplicado: false);

            var pedido = new Pedido(s.pedidoId, s.clienteId, s.nombreCli, paquete, s.almacenOrigen, s.destino);
            almacen.RegistrarPedidoEnRecepcion(pedido);
        }

        // Los primeros 6 pasan del buffer a la Cola de Prioridad; los últimos 4 quedan en el buffer.
        for (int i = 0; i < 6; i++)
            almacen.EncolarSiguienteDesdeBuffer();
    }

    /// <summary>
    /// Genera exactamente <paramref name="cantidad"/> paquetes aleatorios con claves únicas mezcladas
    /// (Fisher-Yates) para evitar sesgos de inserción en el ABB.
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

            paquetes[i] = new Paquete(guia, peso, volumen, cp, servicio, urgencia, desc, "ALM-CDMX", "PR-01");
        }

        return paquetes;
    }
}
