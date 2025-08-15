using System.Configuration;
using System.Data;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Splat;

namespace FtPublisher;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
	/// <inheritdoc />
	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);

		SplatRegistrations.RegisterLazySingleton<MainViewModel>();
		SplatRegistrations.RegisterLazySingleton<MainWindow>();
		SplatRegistrations.RegisterLazySingleton<IPowerShellClient, PowerShellClient>();
		SplatRegistrations.SetupIOC();

		MainWindow mainWindow = Locator.Current.GetService<MainWindow>()
		                     ?? throw new DependencyException("Could not resolve main window");

		mainWindow.Show();
	}
}

public class DependencyException : Exception
{
	public DependencyException(string message) : base(message) {}
}

internal interface IPowerShellClient
{
	IAsyncEnumerable<string?> DotnetBuild(string filePath);
}