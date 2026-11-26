using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TurboDns;

public partial class App : Application
{
	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs ex)
		{
			MessageBox.Show($"UI Error:\n{ex.Exception}", "DNS Changer Error", MessageBoxButton.OK, MessageBoxImage.Error);
			ex.Handled = true;
		};
		ShutdownMode = ShutdownMode.OnExplicitShutdown;
		Window window = CreateSplashWindow();
		window?.Show();
		StartMainAsync(window);
	}

	private Window? CreateSplashWindow()
	{
		try
		{
			Image image = new Image
			{
				Stretch = Stretch.UniformToFill,
				HorizontalAlignment = HorizontalAlignment.Stretch,
				VerticalAlignment = VerticalAlignment.Stretch
			};
			image.Source = new BitmapImage(new Uri("pack://application:,,,/Background.png", UriKind.Absolute));
			return new Window
			{
				Width = 980.0,
				Height = 750.0,
				WindowStartupLocation = WindowStartupLocation.CenterScreen,
				WindowStyle = WindowStyle.None,
				ResizeMode = ResizeMode.NoResize,
				AllowsTransparency = true,
				Background = Brushes.Transparent,
				ShowInTaskbar = false,
				Topmost = true,
				Content = new Border
				{
					CornerRadius = new CornerRadius(14.0),
					Child = image,
					SnapsToDevicePixels = true
				}
			};
		}
		catch
		{
			return null;
		}
	}

	private async Task StartMainAsync(Window? splash)
	{
		try
		{
			await Task.Delay(2500);
			try
			{
				splash?.Close();
			}
			catch
			{
			}
			MainWindow mainWindow = (MainWindow)(MainWindow = new MainWindow());
			ShutdownMode = ShutdownMode.OnMainWindowClose;
			mainWindow.Show();
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Failed to start DNS Changer:\n{ex}", "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
			Shutdown(1);
		}
	}
}
