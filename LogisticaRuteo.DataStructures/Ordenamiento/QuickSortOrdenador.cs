using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.Ordenamiento;

/// <summary>
/// Implementación desde cero de QuickSort con selección de pivote por mediana de tres
/// y optimización de recursión de cola (siempre recursa en la partición menor)
/// para garantizar profundidad de pila O(log n) en lotes de 100,000+ registros.
/// </summary>
public sealed class QuickSortOrdenador<T> : IOrdenador<T>
{
    /// <inheritdoc />
    public string NombreAlgoritmo => "QuickSort (Mediana de 3)";

    /// <inheritdoc />
    public string ComplejidadTeorica => "O(n log n) promedio";

    /// <inheritdoc />
    public long Ordenar(T[] arreglo, Comparison<T> comparador)
    {
        ArgumentNullException.ThrowIfNull(arreglo);
        ArgumentNullException.ThrowIfNull(comparador);

        if (arreglo.Length <= 1)
            return 0;

        long comparaciones = 0;
        OrdenarRango(arreglo, 0, arreglo.Length - 1, comparador, ref comparaciones);
        return comparaciones;
    }

    private static void OrdenarRango(T[] arr, int inicio, int fin, Comparison<T> comparador, ref long comparaciones)
    {
        while (inicio < fin)
        {
            if (fin - inicio < 16)
            {
                OrdenamientoInsercionLocal(arr, inicio, fin, comparador, ref comparaciones);
                return;
            }

            int indicePivote = ParticionarHoareMedianaTres(arr, inicio, fin, comparador, ref comparaciones);

            // Recursión solo sobre el subarreglo más pequeño para acotar la pila a O(log n)
            if (indicePivote - inicio < fin - (indicePivote + 1))
            {
                OrdenarRango(arr, inicio, indicePivote, comparador, ref comparaciones);
                inicio = indicePivote + 1;
            }
            else
            {
                OrdenarRango(arr, indicePivote + 1, fin, comparador, ref comparaciones);
                fin = indicePivote;
            }
        }
    }

    private static int ParticionarHoareMedianaTres(
        T[] arr,
        int inicio,
        int fin,
        Comparison<T> comparador,
        ref long comparaciones)
    {
        int medio = inicio + ((fin - inicio) / 2);

        // Ordenar inicio, medio, fin para seleccionar mediana robusta
        comparaciones++;
        if (comparador(arr[medio], arr[inicio]) < 0)
            Intercambiar(arr, inicio, medio);

        comparaciones++;
        if (comparador(arr[fin], arr[inicio]) < 0)
            Intercambiar(arr, inicio, fin);

        comparaciones++;
        if (comparador(arr[fin], arr[medio]) < 0)
            Intercambiar(arr, medio, fin);

        T pivote = arr[medio];
        int i = inicio - 1;
        int j = fin + 1;

        while (true)
        {
            do
            {
                i++;
                comparaciones++;
            } while (comparador(arr[i], pivote) < 0);

            do
            {
                j--;
                comparaciones++;
            } while (comparador(arr[j], pivote) > 0);

            if (i >= j)
                return j;

            Intercambiar(arr, i, j);
        }
    }

    private static void OrdenamientoInsercionLocal(
        T[] arr,
        int inicio,
        int fin,
        Comparison<T> comparador,
        ref long comparaciones)
    {
        for (int i = inicio + 1; i <= fin; i++)
        {
            T clave = arr[i];
            int j = i - 1;
            while (j >= inicio)
            {
                comparaciones++;
                if (comparador(arr[j], clave) > 0)
                {
                    arr[j + 1] = arr[j];
                    j--;
                }
                else
                {
                    break;
                }
            }
            arr[j + 1] = clave;
        }
    }

    private static void Intercambiar(T[] arr, int a, int b)
    {
        (arr[a], arr[b]) = (arr[b], arr[a]);
    }
}
