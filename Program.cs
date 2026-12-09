using System.Windows.Forms;
using LogisticaRuteo.Forms;

namespace LogisticaRuteo;

/// <summary>
/// Punto de entrada de la aplicación Windows Forms.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Configura la aplicación WinForms y ejecuta la ventana principal.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}