using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Componentes.Tareas
{
    /// <summary>
    /// Tarjeta reutilizable que representa una tarea.
    /// Publica sus datos como propiedades de dependencia (Titulo, Descripcion, Estado...)
    /// y avisa de lo que hace el usuario mediante eventos enrutados
    /// (AvanzarSolicitado y EliminarSolicitado). La tarjeta no decide qué pasa:
    /// solo informa; quien la usa (por ejemplo, TableroTareas) reacciona.
    /// </summary>
    public partial class TarjetaTarea : UserControl
    {
        /// <summary>Formato con el que la tarjeta viaja en una operación de arrastrar y soltar.</summary>
        public const string FormatoArrastre = "Componentes.Tareas.TarjetaTarea";

        // Punto donde se pulsó el ratón (null si no hay un posible arrastre en curso)
        private Point? puntoInicioArrastre;

        public TarjetaTarea()
        {
            InitializeComponent();
        }

        // ═════════════════════════════════════════════════════════════
        //  PROPIEDADES DE DEPENDENCIA (con su valor por defecto)
        // ═════════════════════════════════════════════════════════════

        public static readonly DependencyProperty TituloProperty =
            DependencyProperty.Register(
                nameof(Titulo),
                typeof(string),
                typeof(TarjetaTarea),
                new PropertyMetadata("Nueva tarea"));

        [Category("Tarea")]
        [Description("Texto principal de la tarea. Valor por defecto: «Nueva tarea».")]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value);
        }

        public static readonly DependencyProperty DescripcionProperty =
            DependencyProperty.Register(
                nameof(Descripcion),
                typeof(string),
                typeof(TarjetaTarea),
                new PropertyMetadata("Sin descripción"));

        [Category("Tarea")]
        [Description("Detalle de la tarea que aparece bajo el título. Valor por defecto: «Sin descripción».")]
        public string Descripcion
        {
            get => (string)GetValue(DescripcionProperty);
            set => SetValue(DescripcionProperty, value);
        }

        public static readonly DependencyProperty EstadoProperty =
            DependencyProperty.Register(
                nameof(Estado),
                typeof(EstadoTarea),
                typeof(TarjetaTarea),
                new PropertyMetadata(EstadoTarea.Pendiente));

        [Category("Tarea")]
        [Description("Columna en la que está la tarea: Pendiente, EnProceso o Hecho. Valor por defecto: Pendiente.")]
        public EstadoTarea Estado
        {
            get => (EstadoTarea)GetValue(EstadoProperty);
            set => SetValue(EstadoProperty, value);
        }

        public static readonly DependencyProperty MostrarAccionesProperty =
            DependencyProperty.Register(
                nameof(MostrarAcciones),
                typeof(bool),
                typeof(TarjetaTarea),
                new PropertyMetadata(true));

        [Category("Tarea")]
        [Description("Muestra u oculta los botones → y Eliminar. Valor por defecto: true.")]
        public bool MostrarAcciones
        {
            get => (bool)GetValue(MostrarAccionesProperty);
            set => SetValue(MostrarAccionesProperty, value);
        }

        // ═════════════════════════════════════════════════════════════
        //  EVENTOS ENRUTADOS
        // ═════════════════════════════════════════════════════════════

        public static readonly RoutedEvent AvanzarSolicitadoEvent =
            EventManager.RegisterRoutedEvent(
                nameof(AvanzarSolicitado),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TarjetaTarea));

        [Category("Tarea")]
        [Description("Se produce al pulsar → para pasar la tarea a la columna siguiente.")]
        public event RoutedEventHandler AvanzarSolicitado
        {
            add => AddHandler(AvanzarSolicitadoEvent, value);
            remove => RemoveHandler(AvanzarSolicitadoEvent, value);
        }

        /// <summary>Lanza el evento AvanzarSolicitado.</summary>
        protected virtual void OnAvanzarSolicitado()
        {
            RaiseEvent(new RoutedEventArgs(AvanzarSolicitadoEvent, this));
        }

        public static readonly RoutedEvent EliminarSolicitadoEvent =
            EventManager.RegisterRoutedEvent(
                nameof(EliminarSolicitado),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(TarjetaTarea));

        [Category("Tarea")]
        [Description("Se produce al pulsar Eliminar para quitar la tarea del tablero.")]
        public event RoutedEventHandler EliminarSolicitado
        {
            add => AddHandler(EliminarSolicitadoEvent, value);
            remove => RemoveHandler(EliminarSolicitadoEvent, value);
        }

        /// <summary>Lanza el evento EliminarSolicitado.</summary>
        protected virtual void OnEliminarSolicitado()
        {
            RaiseEvent(new RoutedEventArgs(EliminarSolicitadoEvent, this));
        }

        // Los clics de los botones internos se "traducen" en los eventos de la tarjeta
        private void BotonAvanzar_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            OnAvanzarSolicitado();
        }

        private void BotonEliminar_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            OnEliminarSolicitado();
        }

        // ═════════════════════════════════════════════════════════════
        //  ARRASTRAR (el tablero se encarga de soltar)
        // ═════════════════════════════════════════════════════════════

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);

            // Si se pulsa un botón (→ o Eliminar) no se empieza a arrastrar
            puntoInicioArrastre = EstaDentroDeUnBoton(e.OriginalSource as DependencyObject)
                ? null
                : e.GetPosition(this);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (e.LeftButton != MouseButtonState.Pressed)
            {
                puntoInicioArrastre = null;
                return;
            }

            if (puntoInicioArrastre is not Point inicio)
                return;

            // Solo se arrastra si el ratón se ha movido lo suficiente (evita arrastres al hacer clic)
            Vector distancia = e.GetPosition(this) - inicio;
            if (Math.Abs(distancia.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(distancia.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            puntoInicioArrastre = null;
            Opacity = 0.4;
            try
            {
                DragDrop.DoDragDrop(this, new DataObject(FormatoArrastre, this), DragDropEffects.Move);
            }
            finally
            {
                Opacity = 1;
            }
        }

        private bool EstaDentroDeUnBoton(DependencyObject? elemento)
        {
            while (elemento is not null && elemento != this)
            {
                if (elemento is ButtonBase)
                    return true;

                elemento = elemento is Visual or Visual3D
                    ? VisualTreeHelper.GetParent(elemento)
                    : LogicalTreeHelper.GetParent(elemento);
            }
            return false;
        }
    }
}
