using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Componentes.Tareas;

namespace AppTablero
{
    public partial class MainWindow : Window
    {
        /// <summary>Archivo donde se guardan las tareas: %AppData%\AppTablero\tareas.json</summary>
        private static readonly string RutaArchivo = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AppTablero",
            "tareas.json");

        // Mientras se cargan las tareas al arrancar no se guarda nada
        private bool guardadoAutomatico;

        public MainWindow()
        {
            InitializeComponent();
            CargarTablero();
        }

        // ═════════════════════════════════════════════════════════════
        //  CARGA Y GUARDADO (JSON)
        // ═════════════════════════════════════════════════════════════

        private void CargarTablero()
        {
            bool cargado = false;

            try
            {
                cargado = Tablero.CargarTareas(RutaArchivo);
                if (cargado)
                {
                    int total = Tablero.TotalTareas;
                    MostrarEstado(total == 1 ? "1 tarea cargada del archivo JSON"
                                             : $"{total} tareas cargadas del archivo JSON", true);
                }
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                // Se guarda una copia del archivo dañado antes de que se sobrescriba
                try
                {
                    File.Copy(RutaArchivo, RutaArchivo + ".bak", true);
                }
                catch (Exception copia) when (copia is IOException or UnauthorizedAccessException)
                {
                    // Si ni siquiera se puede copiar, se sigue con el tablero vacío
                }

                MostrarEstado("No se pudo leer el JSON (copia guardada como .bak)", false);
            }

            guardadoAutomatico = true;

            // Primera ejecución: todavía no hay archivo, se crean tres tareas de ejemplo
            if (!cargado && !File.Exists(RutaArchivo))
            {
                Tablero.AgregarTarea("Diseñar la tarjeta",
                    "TarjetaTarea con título, descripción y estado como propiedades de dependencia.");
                Tablero.AgregarTarea("Programar el tablero",
                    "Tres columnas, eventos enrutados y arrastrar y soltar.");
                Tablero.AgregarTarea("Preparar la entrega",
                    "Captura de pantalla, ZIP sin bin ni obj y repositorio de Git.");
            }

            ActualizarResumen();
        }

        private void Guardar()
        {
            try
            {
                Tablero.GuardarTareas(RutaArchivo);
                MostrarEstado($"Guardado automáticamente · {DateTime.Now:HH:mm:ss}", true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MostrarEstado("No se pudo guardar: " + ex.Message, false);
            }
        }

        private void MostrarEstado(string mensaje, bool correcto)
        {
            txtEstadoGuardado.Text = mensaje;
            txtEstadoGuardado.ToolTip = RutaArchivo;
            IndicadorGuardado.Fill = (Brush)FindResource(correcto ? "Color.Exito" : "Color.Error");
        }

        // ═════════════════════════════════════════════════════════════
        //  EVENTOS DE LA VENTANA
        // ═════════════════════════════════════════════════════════════

        private void BotonAgregar_Click(object sender, RoutedEventArgs e)
        {
            string titulo = txtTitulo.Text.Trim();

            if (titulo.Length == 0)
            {
                txtError.Visibility = Visibility.Visible;
                txtTitulo.Focus();
                return;
            }

            Tablero.AgregarTarea(titulo, txtDescripcion.Text);

            txtTitulo.Clear();
            txtDescripcion.Clear();
            txtTitulo.Focus();
        }

        private void TxtTitulo_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtError is not null)
                txtError.Visibility = Visibility.Collapsed;
        }

        // El tablero avisa con su evento enrutado cada vez que cambia algo
        private void Tablero_TareasCambiadas(object sender, RoutedEventArgs e)
        {
            ActualizarResumen();

            if (guardadoAutomatico)
                Guardar();
        }

        private void MostrarArchivo_Click(object sender, RoutedEventArgs e)
        {
            if (File.Exists(RutaArchivo))
            {
                // Abre el Explorador de Windows con el archivo seleccionado
                Process.Start("explorer.exe", $"/select,\"{RutaArchivo}\"");
            }
            else
            {
                MessageBox.Show(this, "Todavía no se ha guardado ninguna tarea.", Title,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ActualizarResumen()
        {
            int total = Tablero.TotalTareas;
            int hechas = Tablero.ContarTareas(EstadoTarea.Hecho);
            double porcentaje = total == 0 ? 0 : 100.0 * hechas / total;

            txtResumen.Text = total == 0 ? "Sin tareas" : $"{hechas} de {total} completadas";
            txtPorcentaje.Text = $"{porcentaje:0} %";
            BarraProgreso.Value = porcentaje;
        }
    }
}
