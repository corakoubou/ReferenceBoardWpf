using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ReferenceBoardWpf.Converters
{
    public sealed class BoolToSelectedBorderConverter : IValueConverter
    {
        private static readonly System.Windows.Media.Brush Sel =new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(255, 74, 163, 255));

        private static readonly System.Windows.Media.Brush Not = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 255, 255, 255));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => (value is bool b && b) ? Sel : Not;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
