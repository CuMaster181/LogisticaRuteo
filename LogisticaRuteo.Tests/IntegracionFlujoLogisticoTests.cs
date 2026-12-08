using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Services.Servicios;

namespace LogisticaRuteo.Tests;

public class IntegracionFlujoLogisticoTests
{
    [Fact]
    public void FlujoCompleto_RecepcionColaVehiculoRollbackYRuteo()
    {
        var almacen = new ServicioAlmacenDespacho();
        var catalogo = new ServicioCatalogoIndexacion();
        var ruteo = new ServicioRuteoLogistico();

        GeneradorDatosAleatorios.CargarDatosDemostracion(almacen, catalogo, ruteo);

        // 1. Registrar nuevo cliente y nuevo pedido Express en buffer de recepción
        var cliente = new Cliente("CLI-TEST", "Cliente Integración", "555-0000", "test@log.mx", "CDMX");
        almacen.RegistrarCliente(cliente);

        var paqueteCritico = new Paquete("GUIA-INT-999", 50.0, 0.5, 76000, TipoServicio.Express, 5, "Equipo crítico", "DOM-03");
        catalogo.IndexarPaquete(paqueteCritico);

        var pedido = new Pedido("PED-INT-999", cliente.Id, cliente.Nombre, paqueteCritico, "ALM-CDMX", "DOM-03");
        almacen.RegistrarPedidoEnRecepcion(pedido);
        Assert.Equal(EstadoPedido.EnRecepcion, pedido.Estado);

        // 2. Enviar todos del buffer a la Cola de Prioridad
        almacen.EncolarTodosDesdeBuffer();
        Assert.Empty(almacen.ObtenerBufferRecepcion());
        Assert.Equal(EstadoPedido.EnColaDespacho, pedido.Estado);

        // 3. Registrar vehículo ligero (30 kg) para validar control estricto de capacidad y rollback
        var vehiculoLigero = new Vehiculo("VEH-MINI", "MINI-01", "Moto Cargo", 30.0, 1.0);
        almacen.RegistrarVehiculo(vehiculoLigero);

        // El primer pedido prioritario en cola (PED-1001, 12.5 kg) cabe en VEH-MINI (quedan 17.5 kg)
        Pedido despachado = almacen.DespacharSiguienteAVehiculo("VEH-MINI");
        Assert.Equal(EstadoPedido.AsignadoAVehiculo, despachado.Estado);
        Assert.Equal("VEH-MINI", despachado.VehiculoAsignadoId);

        // El siguiente prioritario en cola (PED-1005, 18.4 kg) excede los 17.5 kg restantes -> CapacidadVehiculoExcedidaException
        string siguienteId = almacen.ObtenerColaPrioridadOrdenada()[0].Id;
        Assert.Throws<CapacidadVehiculoExcedidaException>(() => almacen.DespacharSiguienteAVehiculo("VEH-MINI"));
        // El pedido sigue intacto en la cima de la cola de prioridad
        Assert.Equal(siguienteId, almacen.ObtenerColaPrioridadOrdenada()[0].Id);

        // 4. Revertir las últimas operaciones con PilaEnlazada (AsignacionVehiculo de despachado -> regresa a cola)
        TrazaOperacion rev1 = almacen.RevertirUltimaOperacion();
        Assert.Equal(TipoOperacionTraza.AsignacionVehiculo, rev1.TipoOperacion);
        Assert.Equal(EstadoPedido.EnColaDespacho, despachado.Estado);
        Assert.Null(despachado.VehiculoAsignadoId);
        Assert.Equal(0, vehiculoLigero.CantidadPedidos);

        // Revertir EncoladoDespacho del pedido en buffer -> regresa al buffer de recepción
        int bufferAntes = almacen.ObtenerBufferRecepcion().Length;
        TrazaOperacion rev2 = almacen.RevertirUltimaOperacion();
        Assert.Equal(TipoOperacionTraza.EncoladoDespacho, rev2.TipoOperacion);
        Assert.Equal(bufferAntes + 1, almacen.ObtenerBufferRecepcion().Length);

        // 5. Indexación y comparación de búsqueda + Ruteo óptimo hacia DOM-03
        ResultadoBusquedaComparativa cmp = catalogo.CompararRendimientoBusqueda("GUIA-INT-999");
        Assert.NotNull(cmp.PaqueteEncontrado);
        Assert.Equal("GUIA-INT-999", cmp.PaqueteEncontrado!.NumeroGuia);

        RutaEntrega ruta = ruteo.CalcularRutaOptima("ALM-CDMX", "DOM-03");
        Assert.True(ruta.ExisteRuta);
        Assert.True(ruta.DistanciaTotalKm > 0);
        Assert.Equal("ALM-CDMX", ruta.SecuenciaNodos[0].Id);
        Assert.Equal("DOM-03", ruta.SecuenciaNodos[^1].Id);
    }
}
