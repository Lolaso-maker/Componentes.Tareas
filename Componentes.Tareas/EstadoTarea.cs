namespace Componentes.Tareas
{
    /// <summary>
    /// Estados por los que pasa una tarea. El orden importa: el botón →
    /// mueve la tarea al estado siguiente (Pendiente → EnProceso → Hecho).
    /// </summary>
    public enum EstadoTarea
    {
        Pendiente,
        EnProceso,
        Hecho
    }
}
