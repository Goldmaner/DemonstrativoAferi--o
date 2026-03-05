using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using DemonstrativoAferição.Models;

namespace DemonstrativoAferição.Converters;

[ValueConversion(typeof(ValidationStatus), typeof(Brush))]
public class StatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is ValidationStatus status)
            return status switch
            {
                ValidationStatus.Autonomia => new SolidColorBrush(Color.FromRgb(46, 125, 50)),
                ValidationStatus.Bloqueio => new SolidColorBrush(Color.FromRgb(183, 28, 28)),
                ValidationStatus.Cronograma => new SolidColorBrush(Color.FromRgb(230, 81, 0)),
                _ => Brushes.Gray
            };
        return Brushes.Gray;
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

[ValueConversion(typeof(bool), typeof(Brush))]
public class BoolToOverrunBrushConverter : IValueConverter
{
    public static readonly BoolToOverrunBrushConverter Instance = new();
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? new SolidColorBrush(Color.FromRgb(255, 235, 59)) : Brushes.Transparent;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}

[ValueConversion(typeof(decimal), typeof(string))]
public class CurrencyConverter : IValueConverter
{
    public static readonly CurrencyConverter Instance = new();
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is decimal d ? d.ToString("N2", new CultureInfo("pt-BR")) : "0,00";
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string s)
        {
            s = s.Replace("R$", "").Replace(" ", "").Trim();
            if (decimal.TryParse(s, NumberStyles.Any, new CultureInfo("pt-BR"), out var result))
                return result;
        }
        return 0m;
    }
}

[ValueConversion(typeof(decimal), typeof(string))]
public class PercentConverter : IValueConverter
{
    public static readonly PercentConverter Instance = new();
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is decimal d
            ? (d == 0 ? "0%" : $"{(int)Math.Round(d * 100)}%")
            : "0%";
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}
