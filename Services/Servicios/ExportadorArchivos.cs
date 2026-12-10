using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;

namespace LogisticaRuteo.Services.Servicios;

/// <summary>
/// Exporta los datos del sistema a JSON y las gráficas y tablas del benchmark a Excel (.xlsx).
/// El .xlsx se escribe directamente en formato OOXML con la librería estándar de .NET (sin dependencias externas):
/// una hoja con las tablas de resultados y la imagen de la gráfica incrustada como dibujo de la hoja.
/// </summary>
public static class ExportadorArchivos
{
    private const int EmuPorPixel = 9525;

    /// <summary>
    /// Serializa cualquier objeto a JSON con sangría.
    /// </summary>
    public static string SerializarJson(object datos) =>
        JsonSerializer.Serialize(datos, new JsonSerializerOptions { WriteIndented = true });

    /// <summary>
    /// Arma el paquete de datos del sistema: pedidos, red logística (nodos y aristas), flota y resultados del benchmark.
    /// </summary>
    public static object ConstruirDatosSistema(
        ServicioAlmacenDespacho almacen,
        ServicioRuteoLogistico ruteo,
        ResultadoOrdenamientoBenchmark[] ordenamientos,
        ResultadoBusquedaBenchmark[] busquedas)
    {
        Pedido[] pedidos = almacen.ObtenerTodosLosPedidos();
        var listaPedidos = new object[pedidos.Length];
        for (int i = 0; i < pedidos.Length; i++)
        {
            Pedido p = pedidos[i];
            listaPedidos[i] = new
            {
                Id = p.Id,
                Cliente = p.NombreCliente,
                Estado = p.Estado.ToString(),
                AlmacenOrigen = p.NodoOrigenId,
                Destino = p.NodoDestinoId,
                Vehiculo = p.VehiculoAsignadoId,
                Guia = p.Paquete.NumeroGuia,
                PesoKg = p.Paquete.PesoKg,
                VolumenM3 = p.Paquete.VolumenM3,
                CodigoPostal = p.Paquete.CodigoPostal,
                Servicio = p.Paquete.Servicio.ToString(),
                NivelUrgencia = p.Paquete.NivelUrgencia,
                PrioridadCompuesta = p.Paquete.PrioridadCompuesta
            };
        }

        NodoDistribucion[] nodos = ruteo.Grafo.ObtenerNodos();
        var listaNodos = new object[nodos.Length];
        for (int i = 0; i < nodos.Length; i++)
        {
            listaNodos[i] = new { Id = nodos[i].Id, Nombre = nodos[i].Nombre, Nivel = nodos[i].Tipo.Etiqueta(), PosX = nodos[i].PosX, PosY = nodos[i].PosY };
        }

        AristaVial[] aristas = ruteo.Grafo.ObtenerTodasLasAristas();
        var listaAristas = new object[aristas.Length];
        for (int i = 0; i < aristas.Length; i++)
        {
            listaAristas[i] = new { Origen = aristas[i].OrigenId, Destino = aristas[i].DestinoId, DistanciaKm = aristas[i].DistanciaKm, Bidireccional = aristas[i].Bidireccional };
        }

        Vehiculo[] flota = almacen.ObtenerFlota();
        var listaFlota = new object[flota.Length];
        for (int i = 0; i < flota.Length; i++)
        {
            Vehiculo v = flota[i];
            listaFlota[i] = new
            {
                Id = v.Id,
                Almacen = v.AlmacenId,
                Placa = v.Placa,
                Modelo = v.Modelo,
                CapacidadKg = v.CapacidadMaximaKg,
                CargaKg = v.CargaActualKg,
                CapacidadM3 = v.CapacidadMaximaM3,
                VolumenM3 = v.VolumenActualM3
            };
        }

        return new
        {
            FechaGeneracion = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            Pedidos = listaPedidos,
            Red = new { Nodos = listaNodos, Aristas = listaAristas },
            Flota = listaFlota,
            Benchmark = new { Ordenamiento = ordenamientos, Busquedas = busquedas }
        };
    }

    /// <summary>
    /// Guarda el benchmark en un libro de Excel: tablas de ordenamiento y búsqueda, y la gráfica como imagen PNG.
    /// </summary>
    /// <param name="ruta">Ruta del archivo .xlsx de destino.</param>
    /// <param name="imagenPng">Gráfica renderizada en formato PNG.</param>
    /// <param name="anchoPx">Ancho de la imagen en píxeles.</param>
    /// <param name="altoPx">Alto de la imagen en píxeles.</param>
    public static void GuardarBenchmarkExcel(
        string ruta,
        ResultadoOrdenamientoBenchmark[] ordenamientos,
        ResultadoBusquedaBenchmark[] busquedas,
        byte[] imagenPng,
        int anchoPx,
        int altoPx)
    {
        ArgumentNullException.ThrowIfNull(imagenPng);

        var hoja = new StringBuilder();
        int fila = 1;

        AppendFila(hoja, fila++, "Banco de pruebas empírico: ordenamiento y búsqueda (tiempos medidos con Stopwatch y CPU)");
        fila++;

        AppendFila(hoja, fila++,
            "Tamaño (N)", "Algoritmo", "Complejidad teórica", "Tiempo reloj (ms)", "Tiempo CPU (ms)",
            "Ticks (100 ns)", "Comparaciones", "Memoria estimada (bytes)", "Verificado");
        for (int i = 0; i < ordenamientos.Length; i++)
        {
            ResultadoOrdenamientoBenchmark o = ordenamientos[i];
            AppendFila(hoja, fila++, o.TamanoLote, o.Algoritmo, o.ComplejidadTeorica, o.TiempoWallMs, o.TiempoCpuMs,
                o.TiempoTicks, o.Comparaciones, o.MemoriaEstimadaBytes, o.VerificadoOrdenado ? "Sí" : "No");
        }
        fila++;

        AppendFila(hoja, fila++,
            "Tamaño (N)", "Hash (ms)", "ABB (ms)", "Secuencial (ms)", "Cmp. prom. hash", "Cmp. prom. ABB",
            "Cmp. prom. secuencial", "Ticks hash", "Ticks ABB", "Ticks secuencial");
        for (int i = 0; i < busquedas.Length; i++)
        {
            ResultadoBusquedaBenchmark b = busquedas[i];
            AppendFila(hoja, fila++, b.TamanoLote, b.TiempoHashMs, b.TiempoAbbMs, b.TiempoSecuencialMs,
                b.PromedioComparacionesHash, b.PromedioComparacionesAbb, b.PromedioComparacionesSecuencial,
                b.TicksHash, b.TicksAbb, b.TicksSecuencial);
        }

        int filaImagen = fila + 1; // índice 0-based de la fila donde se ancla la gráfica
        string hojaXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
            "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
            "<sheetData>" + hoja.ToString() + "</sheetData>" +
            "<drawing r:id=\"rId1\"/></worksheet>";

        string dibujoXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<xdr:wsDr xmlns:xdr=\"http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing\" " +
            "xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\">" +
            "<xdr:oneCellAnchor>" +
            "<xdr:from><xdr:col>0</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>" + filaImagen + "</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from>" +
            "<xdr:ext cx=\"" + (anchoPx * EmuPorPixel) + "\" cy=\"" + (altoPx * EmuPorPixel) + "\"/>" +
            "<xdr:pic>" +
            "<xdr:nvPicPr><xdr:cNvPr id=\"2\" name=\"Grafica benchmark\"/><xdr:cNvPicPr/></xdr:nvPicPr>" +
            "<xdr:blipFill><a:blip xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" r:embed=\"rId1\"/>" +
            "<a:stretch><a:fillRect/></a:stretch></xdr:blipFill>" +
            "<xdr:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"" + (anchoPx * EmuPorPixel) + "\" cy=\"" + (altoPx * EmuPorPixel) + "\"/></a:xfrm>" +
            "<a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></xdr:spPr>" +
            "</xdr:pic><xdr:clientData/></xdr:oneCellAnchor></xdr:wsDr>";

        const string contentTypes =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Default Extension=\"png\" ContentType=\"image/png\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
            "<Override PartName=\"/xl/drawings/drawing1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawing+xml\"/>" +
            "</Types>";

        const string raiz =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "</Relationships>";

        const string workbook =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
            "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
            "<sheets><sheet name=\"Benchmark\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>";

        const string workbookRels =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "</Relationships>";

        const string hojaRels =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing\" Target=\"../drawings/drawing1.xml\"/>" +
            "</Relationships>";

        const string dibujoRels =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"../media/image1.png\"/>" +
            "</Relationships>";

        using FileStream fs = File.Create(ruta);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);
        EscribirTexto(zip, "[Content_Types].xml", contentTypes);
        EscribirTexto(zip, "_rels/.rels", raiz);
        EscribirTexto(zip, "xl/workbook.xml", workbook);
        EscribirTexto(zip, "xl/_rels/workbook.xml.rels", workbookRels);
        EscribirTexto(zip, "xl/worksheets/sheet1.xml", hojaXml);
        EscribirTexto(zip, "xl/worksheets/_rels/sheet1.xml.rels", hojaRels);
        EscribirTexto(zip, "xl/drawings/drawing1.xml", dibujoXml);
        EscribirTexto(zip, "xl/drawings/_rels/drawing1.xml.rels", dibujoRels);

        ZipArchiveEntry imagen = zip.CreateEntry("xl/media/image1.png");
        using (Stream s = imagen.Open())
            s.Write(imagenPng, 0, imagenPng.Length);
    }

    private static void EscribirTexto(ZipArchive zip, string nombre, string contenido)
    {
        ZipArchiveEntry entrada = zip.CreateEntry(nombre);
        using var escritor = new StreamWriter(entrada.Open(), new UTF8Encoding(false));
        escritor.Write(contenido);
    }

    /// <summary>
    /// Agrega una fila de celdas: texto en línea (inlineStr) o número, sin depender de un almacén de cadenas compartido.
    /// </summary>
    private static void AppendFila(StringBuilder sb, int numFila, params object?[] valores)
    {
        sb.Append("<row r=\"").Append(numFila.ToString(CultureInfo.InvariantCulture)).Append("\">");
        for (int c = 0; c < valores.Length; c++)
        {
            object? v = valores[c];
            if (v is null)
                continue;

            string referencia = NombreColumna(c) + numFila.ToString(CultureInfo.InvariantCulture);
            switch (v)
            {
                case double d:
                    sb.Append("<c r=\"").Append(referencia).Append("\"><v>")
                      .Append(d.ToString("R", CultureInfo.InvariantCulture)).Append("</v></c>");
                    break;
                case int or long:
                    sb.Append("<c r=\"").Append(referencia).Append("\"><v>")
                      .Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append("</v></c>");
                    break;
                default:
                    sb.Append("<c r=\"").Append(referencia).Append("\" t=\"inlineStr\"><is><t>")
                      .Append(Escapar(Convert.ToString(v, CultureInfo.InvariantCulture) ?? string.Empty))
                      .Append("</t></is></c>");
                    break;
            }
        }
        sb.Append("</row>");
    }

    private static string NombreColumna(int indice)
    {
        // Suficiente para las tablas del benchmark (menos de 26 columnas)
        return ((char)('A' + indice)).ToString();
    }

    private static string Escapar(string texto) =>
        texto.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
}
