using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ReferenceBoardWpf.Converters
{
    public sealed class BoolToTabBackgroundConverter : IValueConverter
    {
        private static readonly System.Windows.Media.Brush On = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 74, 163, 255));
        private static readonly System.Windows.Media.Brush Off = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(10, 255, 255, 255));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => (value is bool b && b) ? On : Off;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public sealed class BoolToTabBorderConverter : IValueConverter
    {
        private static readonly System.Windows.Media.Brush On = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(140, 74, 163, 255));
        private static readonly System.Windows.Media.Brush Off = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => (value is bool b && b) ? On : Off;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
