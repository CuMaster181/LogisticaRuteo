using LogisticaRuteo.Domain.Exceptions;

namespace LogisticaRuteo.Tests;

/// <summary>
/// Excepción lanzada cuando una afirmación de prueba no se cumple.
/// </summary>
public sealed class AfirmacionFallidaException : Exception
{
    /// <summary>
    /// Crea la excepción con el detalle de la afirmación incumplida.
    /// </summary>
    public AfirmacionFallidaException(string mensaje) : base(mensaje) { }
}

/// <summary>
/// Conjunto mínimo de afirmaciones para el módulo de pruebas integrado (sin dependencia de xUnit).
/// </summary>
public static class Afirmar
{
    /// <summary>
    /// Verifica que el valor real sea igual al esperado.
    /// </summary>
    public static void Igual<T>(T esperado, T real, string contexto)
    {
        if (!EqualityComparer<T>.Default.Equals(esperado, real))
            throw new AfirmacionFallidaException($"{contexto}: se esperaba '{esperado}' pero se obtuvo '{real}'.");
    }

    /// <summary>
    /// Verifica que dos arreglos tengan el mismo contenido y orden.
    /// </summary>
    public static void IgualArreglo<T>(T[] esperado, T[] real, string contexto)
    {
        if (esperado.Length != real.Length)
            throw new AfirmacionFallidaException($"{contexto}: longitud esperada {esperado.Length}, obtenida {real.Length}.");
        for (int i = 0; i < esperado.Length; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(esperado[i], real[i]))
                throw new AfirmacionFallidaException($"{contexto}: en la posición {i} se esperaba '{esperado[i]}' y se obtuvo '{real[i]}'.");
        }
    }

    /// <summary>
    /// Verifica que una condición sea verdadera.
    /// </summary>
    public static void Verdadero(bool condicion, string contexto)
    {
        if (!condicion)
            throw new AfirmacionFallidaException($"{contexto}: la condición debía ser verdadera.");
    }

    /// <summary>
    /// Verifica que una condición sea falsa.
    /// </summary>
    public static void Falso(bool condicion, string contexto)
    {
        if (condicion)
            throw new AfirmacionFallidaException($"{contexto}: la condición debía ser falsa.");
    }

    /// <summary>
    /// Verifica que la referencia sea nula.
    /// </summary>
    public static void Nulo(object? valor, string contexto)
    {
        if (valor is not null)
            throw new AfirmacionFallidaException($"{contexto}: se esperaba nulo.");
    }

    /// <summary>
    /// Verifica que la referencia no sea nula y la devuelve.
    /// </summary>
    public static T NoNulo<T>(T? valor, string contexto) where T : class
    {
        if (valor is null)
            throw new AfirmacionFallidaException($"{contexto}: se esperaba un valor no nulo.");
        return valor;
    }

    /// <summary>
    /// Verifica que un texto contenga un fragmento (sin distinguir mayúsculas).
    /// </summary>
    public static void Contiene(string texto, string fragmento, string contexto)
    {
        if (!texto.Contains(fragmento, StringComparison.OrdinalIgnoreCase))
            throw new AfirmacionFallidaException($"{contexto}: el texto no contiene '{fragmento}'.");
    }

    /// <summary>
    /// Verifica que la acción lance la excepción indicada y la devuelve.
    /// </summary>
    public static TEx Lanza<TEx>(Action accion, string contexto) where TEx : Exception
    {
        try
        {
            accion();
        }
        catch (TEx esperada)
        {
            return esperada;
        }
        catch (Exception otra)
        {
            throw new AfirmacionFallidaException(
                $"{contexto}: se esperaba {typeof(TEx).Name} pero se lanzó {otra.GetType().Name} ({otra.Message}).");
        }
        throw new AfirmacionFallidaException($"{contexto}: no se lanzó {typeof(TEx).Name}.");
    }
}
