using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace TurboDns.Converters;

public class ToastBrushConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		return ((value as string) ?? "Info") switch
		{
			"Success" => (object?)new SolidColorBrush(Color.FromRgb(76, 175, 80)), 
			"Error" => new SolidColorBrush(Color.FromRgb(239, 83, 80)), 
			"Info" => new SolidColorBrush(Color.FromRgb(0, 200, 83)), 
			_ => new SolidColorBrush(Color.FromRgb(0, 200, 83)), 
		};
	}

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		return null;
	}
}
