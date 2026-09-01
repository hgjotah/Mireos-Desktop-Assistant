using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DesktopAssistant.Core.Models;

namespace DesktopAssistant.UI.Converters;

public sealed class SenderToAlignmentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is MessageSender sender)
        {
            return sender == MessageSender.User
                ? System.Windows.HorizontalAlignment.Right
                : System.Windows.HorizontalAlignment.Left;
        }
        return System.Windows.HorizontalAlignment.Left;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public sealed class SenderToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is MessageSender sender)
        {
            return sender switch
            {
                MessageSender.User => "#2d2b55",
                MessageSender.System => "#1a1a2e",
                _ => "#16213e"
            };
        }
        return "#16213e";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public sealed class SenderToMarginConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is MessageSender sender)
        {
            return sender == MessageSender.User
                ? new System.Windows.Thickness(60, 4, 8, 4)
                : new System.Windows.Thickness(8, 4, 60, 4);
        }
        return new System.Windows.Thickness(8, 4, 8, 4);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
