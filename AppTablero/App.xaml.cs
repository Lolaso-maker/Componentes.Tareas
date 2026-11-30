using System.Windows;
using System.Windows.Threading;

namespace AppTablero
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            DispatcherUnhandledException += App_DispatcherUnhandledException;
        }

        // Si algo inesperado falla, se avisa al usuario en lugar de cerrar la aplicación
        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                "Se ha producido un error inesperado:\n\n" + e.Exception.Message,
                "Tablero de tareas",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true;
        }
    }
}
