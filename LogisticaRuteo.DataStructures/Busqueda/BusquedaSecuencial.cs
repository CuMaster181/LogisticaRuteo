using LogisticaRuteo.DataStructures.Lineales;

namespace LogisticaRuteo.DataStructures.Busqueda;

/// <summary>
/// Implementación de búsqueda secuencial lineal O(n) para contrastar empíricamente
/// el costo de recuperación frente a estructuras no lineales (ABB y Tabla Hash).
/// </summary>
public static class BusquedaSecuencial
{
    /// <summary>
    /// Recorre linealmente un arreglo hasta localizar la primera coincidencia.
    /// </summary>
    public static bool IntentarBuscar<T>(
        T[] arreglo,
        Predicate<T> predicado,
        out T? encontrado,
        out int comparaciones)
    {
        ArgumentNullException.ThrowIfNull(arreglo);
        ArgumentNullException.ThrowIfNull(predicado);

        comparaciones = 0;
        for (int i = 0; i < arreglo.Length; i++)
        {
            comparaciones++;
            if (predicado(arreglo[i]))
            {
                encontrado = arreglo[i];
                return true;
            }
        }

        encontrado = default;
        return false;
    }

    /// <summary>
    /// Recorre linealmente un arreglo dinámico propio hasta localizar la primera coincidencia.
    /// </summary>
    public static bool IntentarBuscar<T>(
        ArregloDinamicoPropio<T> arreglo,
        Predicate<T> predicado,
        out T? encontrado,
        out int comparaciones)
    {
        ArgumentNullException.ThrowIfNull(arreglo);
        ArgumentNullException.ThrowIfNull(predicado);

        comparaciones = 0;
        for (int i = 0; i < arreglo.Cantidad; i++)
        {
            comparaciones++;
            T actual = arreglo[i];
            if (predicado(actual))
            {
                encontrado = actual;
                return true;
            }
        }

        encontrado = default;
        return false;
    }
}
