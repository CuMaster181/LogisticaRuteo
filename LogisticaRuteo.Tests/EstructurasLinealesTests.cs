using LogisticaRuteo.DataStructures.Lineales;
using LogisticaRuteo.Domain.Entities;
using LogisticaRuteo.Domain.Enums;
using LogisticaRuteo.Domain.Exceptions;
using LogisticaRuteo.Services.Comparadores;

namespace LogisticaRuteo.Tests;

public class EstructurasLinealesTests
{
    [Fact]
    public void PilaEnlazada_DesapilarYCimaEnPilaVacia_LanzaEstructuraVaciaYInvalidOperation()
    {
        var pila = new PilaEnlazada<string>(capacidadMaxima: 5);

        Assert.True(pila.EstaVacia);
        Assert.Throws<EstructuraVaciaException>(() => pila.Desapilar());
        Assert.ThrowsAny<InvalidOperationException>(() => pila.Desapilar());
        Assert.Throws<EstructuraVaciaException>(() => pila.Cima());
    }

    [Fact]
    public void PilaEnlazada_SuperarCapacidadMaxima_LanzaDesbordamiento()
    {
        var pila = new PilaEnlazada<int>(capacidadMaxima: 2);
        pila.Apilar(10);
        pila.Apilar(20);

        Assert.Throws<DesbordamientoEstructuraException>(() => pila.Apilar(30));
        Assert.Equal(20, pila.Desapilar());
        Assert.Equal(10, pila.Desapilar());
        Assert.True(pila.EstaVacia);
    }

    [Fact]
    public void BufferRecepcionPropio_CrecimientoControladoYExcepcionesDeBorde()
    {
        var buffer = new BufferRecepcionPropio<int>(capacidadInicial: 2, capacidadMaxima: 5);
        Assert.Throws<EstructuraVaciaException>(() => buffer.ExtraerPrimero());

        buffer.Agregar(1);
        buffer.Agregar(2);
        buffer.Agregar(3); // fuerza redimensionamiento 2 -> 4
        Assert.True(buffer.Capacidad >= 4);
        Assert.True(buffer.TotalRedimensionamientos >= 1);

        buffer.Agregar(4);
        buffer.Agregar(5);
        Assert.Throws<DesbordamientoEstructuraException>(() => buffer.Agregar(6));

        Assert.Equal(1, buffer.ExtraerPrimero());
        Assert.Equal(2, buffer.ExtraerPrimero());
        Assert.Equal(3, buffer.Cantidad);
        Assert.True(buffer.MemoriaEstimadaBytes > 0);
    }

    [Fact]
    public void ColaPrioridadHeap_VaciaYDesbordamientoYPrioridadExpressSobreEstandar()
    {
        var cola = new ColaPrioridadHeap<Pedido>(ComparadoresPaquetes.CompararPrioridadDespacho, capacidadInicial: 2, capacidadMaxima: 4);

        Assert.Throws<EstructuraVaciaException>(() => cola.Desencolar());
        Assert.Throws<EstructuraVaciaException>(() => cola.Cima());

        var pEstandar = new Pedido("PED-1", "C1", "Cliente 1",
            new Paquete("G-EST", 5.0, 0.1, 76000, TipoServicio.Estandar, 5, "Normal"), "ALM-CDMX", "DOM-01");
        var pExpressBajaUrg = new Pedido("PED-2", "C1", "Cliente 1",
            new Paquete("G-EXP1", 10.0, 0.2, 76000, TipoServicio.Express, 2, "Express 2"), "ALM-CDMX", "DOM-01");
        var pExpressCritica = new Pedido("PED-3", "C1", "Cliente 1",
            new Paquete("G-EXP5", 15.0, 0.2, 76000, TipoServicio.Express, 5, "Express 5"), "ALM-CDMX", "DOM-01");
        var pEstandar2 = new Pedido("PED-4", "C1", "Cliente 1",
            new Paquete("G-EST2", 2.0, 0.1, 76000, TipoServicio.Estandar, 1, "Normal 1"), "ALM-CDMX", "DOM-01");

        cola.Encolar(pEstandar);
        cola.Encolar(pExpressBajaUrg);
        cola.Encolar(pExpressCritica);
        cola.Encolar(pEstandar2);

        // Desbordamiento en capacidad máxima 4
        Assert.Throws<DesbordamientoEstructuraException>(() => cola.Encolar(pEstandar));

        Assert.Equal("G-EXP5", cola.Desencolar().Paquete.NumeroGuia);
        Assert.Equal("G-EXP1", cola.Desencolar().Paquete.NumeroGuia);
        Assert.Equal("G-EST", cola.Desencolar().Paquete.NumeroGuia);
        Assert.Equal("G-EST2", cola.Desencolar().Paquete.NumeroGuia);
        Assert.True(cola.EstaVacia);
    }

    [Fact]
    public void ColaPrioridadHeap_RedimensionamientoDinamicoConCienElementos()
    {
        var cola = new ColaPrioridadHeap<int>((a, b) => a.CompareTo(b), capacidadInicial: 4, capacidadMaxima: 500);
        for (int i = 100; i >= 1; i--)
            cola.Encolar(i);

        Assert.Equal(100, cola.Cantidad);
        Assert.True(cola.Capacidad >= 100);

        for (int esperado = 1; esperado <= 100; esperado++)
            Assert.Equal(esperado, cola.Desencolar());
    }
}
