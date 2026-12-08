using LogisticaRuteo.Domain.Interfaces;

namespace LogisticaRuteo.DataStructures.Ordenamiento;

/// <summary>
/// Implementación desde cero de Ordenamiento por Inserción (InsertionSort) O(n²)
/// destinada al contraste empírico contra algoritmos O(n log n) en el banco de pruebas.
/// </summary>
public sealed class InsertionSortOrdenador<T> : IOrdenador<T>
{
    /// <inheritdoc />
    public string NombreAlgoritmo => "InsertionSort (Cuadrático)";

    /// <inheritdoc />
    public string ComplejidadTeorica => "O(n²) promedio/peor";

    /// <inheritdoc />
    public long Ordenar(T[] arreglo, Comparison<T> comparador)
    {
        ArgumentNullException.ThrowIfNull(arreglo);
        ArgumentNullException.ThrowIfNull(comparador);

        if (arreglo.Length <= 1)
            return 0;

        long comparaciones = 0;
        for (int i = 1; i < arreglo.Length; i++)
        {
            T actual = arreglo[i];
            int j = i - 1;

            while (j >= 0)
            {
                comparaciones++;
                if (comparador(arreglo[j], actual) > 0)
                {
                    arreglo[j + 1] = arreglo[j];
                    j--;
                }
                else
                {
                    break;
                }
            }
            arreglo[j + 1] = actual;
        }

        return comparaciones;
    }
}
