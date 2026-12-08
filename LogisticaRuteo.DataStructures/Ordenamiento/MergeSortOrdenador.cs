using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.Ordenamiento;

/// <summary>
/// Implementación desde cero de MergeSort estable O(n log n) garantizado en peor caso,
/// utilizando un único arreglo auxiliar preasignado en O(n) espacio.
/// </summary>
public sealed class MergeSortOrdenador<T> : IOrdenador<T>
{
    /// <inheritdoc />
    public string NombreAlgoritmo => "MergeSort (Estable)";

    /// <inheritdoc />
    public string ComplejidadTeorica => "O(n log n) peor caso";

    /// <inheritdoc />
    public long Ordenar(T[] arreglo, Comparison<T> comparador)
    {
        ArgumentNullException.ThrowIfNull(arreglo);
        ArgumentNullException.ThrowIfNull(comparador);

        if (arreglo.Length <= 1)
            return 0;

        var auxiliar = new T[arreglo.Length];
        long comparaciones = 0;
        OrdenarRecursivo(arreglo, auxiliar, 0, arreglo.Length - 1, comparador, ref comparaciones);
        return comparaciones;
    }

    private static void OrdenarRecursivo(
        T[] arr,
        T[] aux,
        int izquierda,
        int derecha,
        Comparison<T> comparador,
        ref long comparaciones)
    {
        if (izquierda >= derecha)
            return;

        int medio = izquierda + ((derecha - izquierda) / 2);
        OrdenarRecursivo(arr, aux, izquierda, medio, comparador, ref comparaciones);
        OrdenarRecursivo(arr, aux, medio + 1, derecha, comparador, ref comparaciones);
        Mezclar(arr, aux, izquierda, medio, derecha, comparador, ref comparaciones);
    }

    private static void Mezclar(
        T[] arr,
        T[] aux,
        int izquierda,
        int medio,
        int derecha,
        Comparison<T> comparador,
        ref long comparaciones)
    {
        for (int k = izquierda; k <= derecha; k++)
            aux[k] = arr[k];

        int i = izquierda;
        int j = medio + 1;

        for (int k = izquierda; k <= derecha; k++)
        {
            if (i > medio)
            {
                arr[k] = aux[j++];
            }
            else if (j > derecha)
            {
                arr[k] = aux[i++];
            }
            else
            {
                comparaciones++;
                if (comparador(aux[i], aux[j]) <= 0)
                    arr[k] = aux[i++];
                else
                    arr[k] = aux[j++];
            }
        }
    }
}
