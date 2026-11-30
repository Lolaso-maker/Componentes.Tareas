# Tablero de tareas con componentes propios (UD3 · Prueba técnica 3.1)

Aplicación WPF (.NET 10) con un tablero de tres columnas: **Pendiente**, **En proceso** y **Hecho**.
El tablero y las tarjetas son **controles de usuario reutilizables** que están en una biblioteca aparte.

## Estructura de la solución

```
Componentes.Tareas.slnx
├── Componentes.Tareas/          ← Biblioteca de controles de usuario de WPF (DLL)
│   ├── EstadoTarea.cs           enum Pendiente / EnProceso / Hecho
│   ├── TareaGuardada.cs         datos que se guardan en el JSON
│   ├── TarjetaTarea.xaml(.cs)   control de la tarjeta
│   └── TableroTareas.xaml(.cs)  control del tablero (Grid de 3 columnas)
└── AppTablero/                  ← Aplicación WPF que usa la biblioteca
    ├── App.xaml(.cs)            estilos de la aplicación
    ├── MainWindow.xaml(.cs)     formulario + vista previa + tablero
    └── TextoVacioAValorPorDefecto.cs
```

`AppTablero` tiene una **referencia de proyecto** a `Componentes.Tareas`.

## Cómo ejecutarla

1. Abrir `Componentes.Tareas.slnx` con Visual Studio 2022 (17.13 o superior) o Visual Studio 2026.
2. Comprobar que **AppTablero** es el proyecto de inicio (clic derecho → *Establecer como proyecto de inicio*).
3. Pulsar **F5**.

La primera vez aparecen tres tareas de ejemplo en «Pendiente».

## Qué hace cada componente

### TarjetaTarea

| Propiedad de dependencia | Tipo | Valor por defecto |
|---|---|---|
| `Titulo` | `string` | «Nueva tarea» |
| `Descripcion` | `string` | «Sin descripción» |
| `Estado` | `EstadoTarea` | `Pendiente` |
| `MostrarAcciones` | `bool` | `true` |

* Todas llevan `[Category("Tarea")]` y `[Description(...)]`, así que aparecen agrupadas y explicadas en la ventana **Propiedades**.
* `Titulo` y `Descripcion` están enlazadas a los `TextBlock` con `Binding`.
* El color de la barra lateral y la etiqueta de estado cambian según `Estado` (con `DataTrigger`). En «Hecho» el título se tacha y se oculta el botón →.
* Eventos enrutados: `AvanzarSolicitado` y `EliminarSolicitado`, cada uno con su método protegido `OnAvanzarSolicitado()` / `OnEliminarSolicitado()`, que llama a `RaiseEvent`.
* Se puede arrastrar con el ratón (`DragDrop.DoDragDrop`).

### TableroTareas

* `Grid` de tres columnas; cada una tiene su título, un contador y un `StackPanel` dentro de un `ScrollViewer` con un fondo de color distinto.
* `AgregarTarea(titulo, descripcion)` crea la tarjeta en «Pendiente» y se suscribe a sus eventos:
  * **→** la mueve a la columna siguiente y actualiza su `Estado`.
  * **Eliminar** la quita del tablero.
* **Arrastrar y soltar**: las columnas reciben el evento `Drop`; la tarjeta se coloca a la altura a la que se suelta y la columna se resalta mientras se arrastra encima.
* **Persistencia**: `GuardarTareas(ruta)` y `CargarTareas(ruta)` en JSON (los estados se guardan como texto).
* Evento enrutado `TareasCambiadas`, que la ventana usa para guardar automáticamente y actualizar el progreso.

## Persistencia

Las tareas se guardan solas cada vez que cambia algo, en:

```
%AppData%\AppTablero\tareas.json
```

El botón **Mostrar el archivo JSON** abre esa carpeta con el archivo seleccionado.
Para volver a empezar con las tareas de ejemplo, basta con borrar ese archivo.

## Captura de la ventana Propiedades

En `MainWindow.xaml` hay una `TarjetaTarea` usada como **vista previa**. Para la captura:

1. Abrir `MainWindow.xaml` en el diseñador.
2. Poner el cursor dentro de la etiqueta `<componentes:TarjetaTarea x:Name="VistaPrevia" ...>`.
3. En la ventana **Propiedades** aparece la categoría **Tarea** con `Titulo`, `Descripcion`, `Estado` y `MostrarAcciones`.

## Comprobación de la rúbrica

| Criterio | Dónde se ve |
|---|---|
| CE b) Componentes reutilizables | `TarjetaTarea` y `TableroTareas` están en la biblioteca `Componentes.Tareas`; la app los usa (el tablero y la vista previa). |
| CE c) Propiedades con valor por defecto | `PropertyMetadata` de cada propiedad; el estado empieza en `Pendiente`. |
| CE d) Eventos y acciones | → pasa la tarea a la columna siguiente; Eliminar la quita. |
| CE h) Aplicación que usa los componentes | Desde la ventana se añaden tareas (dos `TextBox` + botón Añadir). |
