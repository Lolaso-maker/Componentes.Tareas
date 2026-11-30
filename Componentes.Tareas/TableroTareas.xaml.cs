using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Componentes.Tareas
{
    /// <summary>
    /// Tablero de tres columnas (Pendiente, En proceso y Hecho) que contiene
    /// tarjetas <see cref="TarjetaTarea"/>. Permite añadir tareas, moverlas con
    /// el botón → o arrastrándolas, eliminarlas y guardarlas/cargarlas en JSON.
    /// </summary>
    public partial class TableroTareas : UserControl
    {
        // Opciones del JSON: indentado, con los estados como texto ("EnProceso")
        // y sin escapar las tildes ni la ñ, para que el archivo se lea bien.
        private static readonly JsonSerializerOptions OpcionesJson = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };

        public TableroTareas()
        {
            InitializeComponent();

            // Si un arrastre termina fuera de una columna (o se cancela con Esc),
            // se quita el resaltado de las columnas.
            AddHandler(DragDrop.QueryContinueDragEvent,
                new QueryContinueDragEventHandler(Tablero_QueryContinueDrag), true);

            ActualizarColumnas();
        }

        // ═════════════════════════════════════════════════════════════
        //  EVENTO DEL TABLERO
        // ═════════════════════════════════════════════════════════════

        public static readonly RoutedEvent TareasCambiadasEvent =
            EventManager.RegisterRoutedEvent(
                nameof(TareasCambiadas),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TableroTareas));

        [Category("Tablero")]
        [Description("Se produce cada vez que se añade, mueve, elimina o carga una tarea.")]
        public event RoutedEventHandler TareasCambiadas
        {
            add => AddHandler(TareasCambiadasEvent, value);
            remove => RemoveHandler(TareasCambiadasEvent, value);
        }

        /// <summary>Actualiza los contadores y lanza el evento TareasCambiadas.</summary>
        protected virtual void OnTareasCambiadas()
        {
            ActualizarColumnas();
            RaiseEvent(new RoutedEventArgs(TareasCambiadasEvent, this));
        }

        // ═════════════════════════════════════════════════════════════
        //  MÉTODOS PÚBLICOS
        // ═════════════════════════════════════════════════════════════

        /// <summary>
        /// Crea una tarjeta en la columna «Pendiente» y se suscribe a sus eventos.
        /// Si el título o la descripción llegan vacíos, la tarjeta conserva
        /// sus valores por defecto.
        /// </summary>
        public TarjetaTarea AgregarTarea(string titulo, string descripcion)
        {
            TarjetaTarea tarjeta = CrearTarjeta(titulo, descripcion, EstadoTarea.Pendiente);
            PanelPendiente.Children.Add(tarjeta);

            OnTareasCambiadas();
            return tarjeta;
        }

        /// <summary>Número de tareas que hay en una columna.</summary>
        public int ContarTareas(EstadoTarea estado) => ObtenerPanel(estado).Children.Count;

        /// <summary>Número total de tareas del tablero.</summary>
        [Browsable(false)]
        public int TotalTareas =>
            PanelPendiente.Children.Count + PanelEnProceso.Children.Count + PanelHecho.Children.Count;

        /// <summary>Devuelve los datos de todas las tareas, columna a columna y en orden.</summary>
        public List<TareaGuardada> ObtenerTareas()
        {
            return TodasLasTarjetas()
                .Select(t => new TareaGuardada
                {
                    Titulo = t.Titulo,
                    Descripcion = t.Descripcion,
                    Estado = t.Estado
                })
                .ToList();
        }

        /// <summary>Guarda todas las tareas en un archivo JSON.</summary>
        public void GuardarTareas(string ruta)
        {
            string? carpeta = Path.GetDirectoryName(Path.GetFullPath(ruta));
            if (!string.IsNullOrEmpty(carpeta))
                Directory.CreateDirectory(carpeta);

            string json = JsonSerializer.Serialize(ObtenerTareas(), OpcionesJson);

            // Se escribe primero en un temporal y luego se reemplaza el archivo:
            // así nunca queda un JSON a medias si algo falla al escribir.
            string temporal = ruta + ".tmp";
            File.WriteAllText(temporal, json);
            File.Move(temporal, ruta, true);
        }

        /// <summary>
        /// Sustituye las tareas del tablero por las del archivo JSON.
        /// Devuelve false si el archivo no existe.
        /// </summary>
        public bool CargarTareas(string ruta)
        {
            if (!File.Exists(ruta))
                return false;

            // Primero se lee todo: si el JSON está mal, salta la excepción
            // antes de tocar el tablero.
            List<TareaGuardada> tareas =
                JsonSerializer.Deserialize<List<TareaGuardada>>(File.ReadAllText(ruta), OpcionesJson)
                ?? new List<TareaGuardada>();

            QuitarTodasLasTarjetas();

            foreach (TareaGuardada tarea in tareas)
            {
                if (tarea is null)
                    continue;

                EstadoTarea estado = Enum.IsDefined(tarea.Estado) ? tarea.Estado : EstadoTarea.Pendiente;
                ObtenerPanel(estado).Children.Add(CrearTarjeta(tarea.Titulo, tarea.Descripcion, estado));
            }

            OnTareasCambiadas();
            return true;
        }

        // ═════════════════════════════════════════════════════════════
        //  RESPUESTA A LOS EVENTOS DE LAS TARJETAS
        // ═════════════════════════════════════════════════════════════

        private void Tarjeta_AvanzarSolicitado(object sender, RoutedEventArgs e)
        {
            if (sender is not TarjetaTarea tarjeta)
                return;

            e.Handled = true;

            if (tarjeta.Estado == EstadoTarea.Hecho)
                return; // ya está en la última columna

            EstadoTarea siguiente = tarjeta.Estado == EstadoTarea.Pendiente
                ? EstadoTarea.EnProceso
                : EstadoTarea.Hecho;

            MoverTarjeta(tarjeta, siguiente);
        }

        private void Tarjeta_EliminarSolicitado(object sender, RoutedEventArgs e)
        {
            if (sender is not TarjetaTarea tarjeta)
                return;

            e.Handled = true;

            DesuscribirEventos(tarjeta);
            QuitarDeSuColumna(tarjeta);
            OnTareasCambiadas();
        }

        // ═════════════════════════════════════════════════════════════
        //  ARRASTRAR Y SOLTAR
        // ═════════════════════════════════════════════════════════════

        private void Columna_DragOver(object sender, DragEventArgs e)
        {
            Border columna = (Border)sender;

            if (ObtenerTarjetaArrastrada(e) is null)
            {
                e.Effects = DragDropEffects.None;
            }
            else
            {
                e.Effects = DragDropEffects.Move;
                ResaltarColumna(columna);
            }

            e.Handled = true;
        }

        private void Columna_DragLeave(object sender, DragEventArgs e)
        {
            // DragLeave también salta al pasar por encima de las tarjetas de la
            // propia columna; solo se quita el resaltado si el ratón ha salido de verdad.
            Border columna = (Border)sender;
            Point p = e.GetPosition(columna);

            bool fuera = p.X < 0 || p.Y < 0 || p.X >= columna.ActualWidth || p.Y >= columna.ActualHeight;
            if (fuera)
                columna.ClearValue(Border.BorderBrushProperty);
        }

        private void Columna_Drop(object sender, DragEventArgs e)
        {
            ResaltarColumna(null);

            TarjetaTarea? tarjeta = ObtenerTarjetaArrastrada(e);
            if (tarjeta is null || sender is not Border { Tag: EstadoTarea destino })
                return;

            // La tarjeta se coloca a la altura a la que se suelta
            StackPanel panel = ObtenerPanel(destino);
            int indice = CalcularIndiceInsercion(panel, e.GetPosition(panel), tarjeta);

            MoverTarjeta(tarjeta, destino, indice);
            e.Handled = true;
        }

        private void Tablero_QueryContinueDrag(object sender, QueryContinueDragEventArgs e)
        {
            bool botonSuelto = (e.KeyStates & DragDropKeyStates.LeftMouseButton) == 0;
            if (e.EscapePressed || botonSuelto)
                ResaltarColumna(null);
        }

        /// <summary>Devuelve la tarjeta que se arrastra, solo si pertenece a este tablero.</summary>
        private TarjetaTarea? ObtenerTarjetaArrastrada(DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(TarjetaTarea.FormatoArrastre))
                return null;

            return e.Data.GetData(TarjetaTarea.FormatoArrastre) is TarjetaTarea tarjeta
                   && EsDeEsteTablero(tarjeta)
                ? tarjeta
                : null;
        }

        /// <summary>Posición de la lista en la que hay que insertar según la altura del ratón.</summary>
        private static int CalcularIndiceInsercion(StackPanel panel, Point raton, TarjetaTarea arrastrada)
        {
            int indice = 0;
            foreach (UIElement hijo in panel.Children)
            {
                if (hijo == arrastrada)
                    continue; // no cuenta: se quita antes de insertarla

                if (hijo is FrameworkElement elemento)
                {
                    double mitad = elemento.TranslatePoint(new Point(0, 0), panel).Y + elemento.ActualHeight / 2;
                    if (raton.Y < mitad)
                        return indice;
                }
                indice++;
            }
            return indice;
        }

        private void ResaltarColumna(Border? columna)
        {
            foreach (Border c in new[] { ColumnaPendiente, ColumnaEnProceso, ColumnaHecho })
            {
                if (c == columna)
                    c.BorderBrush = (Brush)FindResource($"{(EstadoTarea)c.Tag}.Acento");
                else
                    c.ClearValue(Border.BorderBrushProperty);
            }
        }

        // ═════════════════════════════════════════════════════════════
        //  MÉTODOS AUXILIARES
        // ═════════════════════════════════════════════════════════════

        private TarjetaTarea CrearTarjeta(string? titulo, string? descripcion, EstadoTarea estado)
        {
            TarjetaTarea tarjeta = new TarjetaTarea
            {
                Estado = estado,
                Margin = new Thickness(0, 0, 0, 10)
            };

            // Si no llega texto se mantienen los valores por defecto de la tarjeta
            if (!string.IsNullOrWhiteSpace(titulo))
                tarjeta.Titulo = titulo.Trim();

            if (!string.IsNullOrWhiteSpace(descripcion))
                tarjeta.Descripcion = descripcion.Trim();

            tarjeta.AvanzarSolicitado += Tarjeta_AvanzarSolicitado;
            tarjeta.EliminarSolicitado += Tarjeta_EliminarSolicitado;

            return tarjeta;
        }

        private void DesuscribirEventos(TarjetaTarea tarjeta)
        {
            tarjeta.AvanzarSolicitado -= Tarjeta_AvanzarSolicitado;
            tarjeta.EliminarSolicitado -= Tarjeta_EliminarSolicitado;
        }

        /// <summary>Saca la tarjeta de su columna, cambia su Estado y la pone en la columna destino.</summary>
        private void MoverTarjeta(TarjetaTarea tarjeta, EstadoTarea destino, int indice = -1)
        {
            QuitarDeSuColumna(tarjeta);
            tarjeta.Estado = destino;

            StackPanel panel = ObtenerPanel(destino);
            if (indice < 0 || indice > panel.Children.Count)
                panel.Children.Add(tarjeta);
            else
                panel.Children.Insert(indice, tarjeta);

            OnTareasCambiadas();
        }

        private static void QuitarDeSuColumna(TarjetaTarea tarjeta)
        {
            if (tarjeta.Parent is Panel columna)
                columna.Children.Remove(tarjeta);
        }

        private void QuitarTodasLasTarjetas()
        {
            foreach (TarjetaTarea tarjeta in TodasLasTarjetas().ToList())
                DesuscribirEventos(tarjeta);

            PanelPendiente.Children.Clear();
            PanelEnProceso.Children.Clear();
            PanelHecho.Children.Clear();
        }

        private bool EsDeEsteTablero(TarjetaTarea tarjeta) =>
            tarjeta.Parent == PanelPendiente ||
            tarjeta.Parent == PanelEnProceso ||
            tarjeta.Parent == PanelHecho;

        private IEnumerable<TarjetaTarea> TodasLasTarjetas() =>
            PanelPendiente.Children.OfType<TarjetaTarea>()
                .Concat(PanelEnProceso.Children.OfType<TarjetaTarea>())
                .Concat(PanelHecho.Children.OfType<TarjetaTarea>());

        private StackPanel ObtenerPanel(EstadoTarea estado) => estado switch
        {
            EstadoTarea.Pendiente => PanelPendiente,
            EstadoTarea.EnProceso => PanelEnProceso,
            EstadoTarea.Hecho => PanelHecho,
            _ => throw new ArgumentOutOfRangeException(nameof(estado))
        };

        private void ActualizarColumnas()
        {
            ActualizarColumna(PanelPendiente, ContadorPendiente, VacioPendiente);
            ActualizarColumna(PanelEnProceso, ContadorEnProceso, VacioEnProceso);
            ActualizarColumna(PanelHecho, ContadorHecho, VacioHecho);
        }

        private static void ActualizarColumna(Panel panel, TextBlock contador, UIElement vacio)
        {
            int numero = panel.Children.Count;
            contador.Text = numero.ToString();
            vacio.Visibility = numero == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
