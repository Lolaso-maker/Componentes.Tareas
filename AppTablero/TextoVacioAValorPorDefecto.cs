using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AppTablero
{
    /// <summary>
    /// Conversor para la vista previa: si el texto está vacío devuelve
    /// DependencyProperty.UnsetValue y el enlace deja que la tarjeta muestre
    /// el valor por defecto de su propiedad (el definido en PropertyMetadata).
    /// </summary>
    public class TextoVacioAValorPorDefecto : IValueConverter
    {
        public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string texto && !string.IsNullOrWhiteSpace(texto)
                ? texto.Trim()
                : DependencyProperty.UnsetValue;
        }

        public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
