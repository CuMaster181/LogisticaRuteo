namespace LogisticaRuteo.UI;

internal static class Program
{
    /// <summary>
    /// Punto de entrada principal de la aplicación Windows Forms.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
