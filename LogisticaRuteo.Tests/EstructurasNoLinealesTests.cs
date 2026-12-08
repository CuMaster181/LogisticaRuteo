using LogisticaRuteo.DataStructures.Busqueda;
using LogisticaRuteo.DataStructures.NoLineales;

namespace LogisticaRuteo.Tests;

public class EstructurasNoLinealesTests
{
    [Fact]
    public void ArbolBinarioBusqueda_InsercionBusquedaYEliminacionTresCasos()
    {
        var abb = new ArbolBinarioBusqueda<int, string>();
        // Árbol:
        //        50
        //      /    \
        //     30     70
        //    /  \   /  \
        //   20  40 60  80
        //          /
        //         55
        int[] claves = [50, 30, 70, 20, 40, 60, 80, 55];
        foreach (int c in claves)
            abb.Insertar(c, $"Val-{c}");

        Assert.Equal(8, abb.Cantidad);
        Assert.True(abb.IntentarBuscar(60, out string? v60, out int cmp));
        Assert.Equal("Val-60", v60);
        Assert.True(cmp > 0);

        // Caso 1: Eliminar nodo hoja (20)
        Assert.True(abb.Eliminar(20));
        Assert.False(abb.ContieneClave(20));
        Assert.Equal(7, abb.Cantidad);

        // Caso 2: Eliminar nodo con un solo hijo (60 tiene hijo izquierdo 55)
        Assert.True(abb.Eliminar(60));
        Assert.False(abb.ContieneClave(60));
        Assert.True(abb.ContieneClave(55));
        Assert.Equal(6, abb.Cantidad);

        // Caso 3: Eliminar nodo con dos hijos (50 es la raíz con subárbol izq 30 y der 70)
        Assert.True(abb.Eliminar(50));
        Assert.False(abb.ContieneClave(50));
        Assert.Equal(5, abb.Cantidad);

        // Verificar que InOrden sigue estrictamente ordenado
        string[] inOrden = abb.RecorrerInOrden();
        Assert.Equal(["Val-30", "Val-40", "Val-55", "Val-70", "Val-80"], inOrden);
        Assert.NotEmpty(abb.RecorrerPreOrden());
        Assert.NotEmpty(abb.RecorrerPostOrden());
        Assert.True(abb.ObtenerAltura() >= 3);
        Assert.False(abb.Eliminar(999));
    }

    [Fact]
    public void TablaHash_ColisionesForzadasYRehashingDinamico()
    {
        // Inyectamos función hash que colisiona todas las claves en la cubeta 0
        var hashColision = new TablaHash<string, int>(capacidadInicial: 5, funcionHashPersonalizada: _ => 0);

        hashColision.Insertar("GUIA-A", 1);
        hashColision.Insertar("GUIA-B", 2);
        hashColision.Insertar("GUIA-C", 3);
        Assert.True(hashColision.ColisionesTotales >= 2);

        Assert.True(hashColision.IntentarBuscar("GUIA-B", out int valB, out int cmpB));
        Assert.Equal(2, valB);
        Assert.True(cmpB >= 2);

        Assert.True(hashColision.Eliminar("GUIA-B"));
        Assert.False(hashColision.ContieneClave("GUIA-B"));
        Assert.True(hashColision.ContieneClave("GUIA-C"));

        // Probar rehashing dinámico en tabla hash estándar
        var hashEstandar = new TablaHash<string, int>(capacidadInicial: 5);
        int capacidadInicial = hashEstandar.CapacidadCubetas;
        for (int i = 0; i < 40; i++)
            hashEstandar.Insertar($"G-{i:D4}", i);

        Assert.Equal(40, hashEstandar.Cantidad);
        Assert.True(hashEstandar.CapacidadCubetas > capacidadInicial);
        Assert.True(hashEstandar.TotalRehashings >= 1);
        Assert.True(hashEstandar.FactorCarga <= 0.75);

        for (int i = 0; i < 40; i++)
        {
            Assert.True(hashEstandar.IntentarBuscar($"G-{i:D4}", out int encontrado, out _));
            Assert.Equal(i, encontrado);
        }
    }

    [Fact]
    public void BusquedaSecuencial_EncuentraYCuentaComparacionesExactas()
    {
        int[] datos = [10, 25, 30, 45, 60];
        bool ok = BusquedaSecuencial.IntentarBuscar(datos, x => x == 45, out int encontrado, out int cmp);
        Assert.True(ok);
        Assert.Equal(45, encontrado);
        Assert.Equal(4, cmp);

        bool noOk = BusquedaSecuencial.IntentarBuscar(datos, x => x == 99, out _, out int cmpNo);
        Assert.False(noOk);
        Assert.Equal(5, cmpNo);
    }
}
