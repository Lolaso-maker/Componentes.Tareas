namespace Componentes.Tareas
{
    /// <summary>
    /// Datos de una tarea tal y como se guardan en el archivo JSON.
    /// Es una clase sencilla (solo datos) para no serializar el control visual.
    /// </summary>
    public class TareaGuardada
    {
        public string Titulo { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public EstadoTarea Estado { get; set; } = EstadoTarea.Pendiente;
    }
}
