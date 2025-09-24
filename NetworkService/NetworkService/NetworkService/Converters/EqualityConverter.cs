using System;
using System.Globalization;
using System.Windows.Data;

namespace NetworkService.Converters
{
    // Vraca tacno ako su value i parameter jednaki (koristi se za RadioButton)
    public class EqualityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (parameter == null) return false;
            return string.Equals(System.Convert.ToString(value, CultureInfo.InvariantCulture), System.Convert.ToString(parameter, CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isChecked = value is bool b && b;
            if (!isChecked)
            {
                // When unchecked in a radio group, ignore
                return Binding.DoNothing;
            }
            return parameter?.ToString();
        }
    }
}
