using System.Configuration;
using System.Data;
using System.Management.Automation;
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
		SplatRegistrations.RegisterLazySingleton<IExecutePowerShell, ExecutePowerShell>();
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

internal interface IExecutePowerShell
{
	string Greeting { get; }
	Task<string> Execute(string filePath);
}

internal sealed class ExecutePowerShell : IExecutePowerShell
{
	/// <inheritdoc />
	public string Greeting => "Hello!!!";

	public async Task<string> Execute(string filePath)
	{
		using var shell = PowerShell.Create();

		shell.AddCommand("dotnet").AddArgument("publish").AddArgument(filePath);

		var outputList = new PSDataCollection<string>();

		await shell.InvokeAsync<PSObject, string>(input: null, outputList);

		return outputList.JoinString(Environment.NewLine);
	}
}