using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FtPublisher.PowerShell;
using FtPublisher.PublishSettings;
using Microsoft.Win32;
using Splat;

namespace FtPublisher;

internal sealed partial class MainViewModel : ObservableObject
{
	private const string DotnetProjectExtension = ".csproj";
	private const string PublishProfileExtension = ".PublishSettings";

	private readonly IPowerShellClient _powerShellClient;

	[ObservableProperty] private ObservableCollection<string?> _shellOutput = [];
	[ObservableProperty, NotifyCanExecuteChangedFor(nameof(BuildProjectCommand))] private string? _projectPath;
	[ObservableProperty, NotifyCanExecuteChangedFor(nameof(BuildProjectCommand))] private string? _publishProfilePath;


	[DependencyInjectionConstructor]
	public MainViewModel(IPowerShellClient powerShellClient) => _powerShellClient = powerShellClient;

	private bool CanBuildProject => ProjectExists() && PublishProfileExists();

	private bool PublishProfileExists()
		=> PublishProfilePath is not null
		&& PublishProfilePath.Length > PublishProfileExtension.Length
		&& PublishProfilePath.EndsWith(PublishProfileExtension)
		&& File.Exists(PublishProfilePath);

	private bool ProjectExists()
		=> ProjectPath is not null
		&& ProjectPath.Length > DotnetProjectExtension.Length
		&& ProjectPath.EndsWith(DotnetProjectExtension)
		&& File.Exists(ProjectPath);


	[RelayCommand(CanExecute = nameof(CanBuildProject))]
	private async Task BuildProject()
	{
		if (ProjectPath is null) return;

		ShellOutput.Clear();

		ShellOutput.Add("-- Starting dotnet publish --");

		await foreach (string? log in _powerShellClient.DotnetBuild(ProjectPath)) ShellOutput.Add(log);

		ShellOutput.Add("-- Finished building project --");
	}

	[RelayCommand]
	private void SelectProjectFile()
	{
		var dialog = new OpenFileDialog
		{
			FileName = "project",
			DefaultExt = DotnetProjectExtension,
			Filter = "Dotnet project (.csproj)|*.csproj"
		};

		bool? result = dialog.ShowDialog();

		if (result is true) ProjectPath = dialog.FileName;
	}

	[RelayCommand]
	private void SelectPublishProfileFile()
	{
		var dialog = new OpenFileDialog
		{
			FileName = "publish",
			DefaultExt = DotnetProjectExtension,
			Filter = "Publish Profile (.PublishSettings)|*.PublishSettings"
		};

		bool? result = dialog.ShowDialog();

		if (result is true) PublishProfilePath = dialog.FileName;
		GetFtpSettings();
	}

	private void GetFtpSettings()
	{
		if (PublishProfilePath is null) return;

		PublishSettingsReader.GetFtpPublishSettings(PublishProfilePath).Switch(
			ok => Settings = ok,
			err => Error = err.WrapForUser("Error getting ftp settings from user profile")
		);
	}

	[ObservableProperty] private FtpPublishSettings? _settings;
	[ObservableProperty] private Error? _error;
}

internal interface IPublishProfileStore
{
	PublishProfile[] GetProfiles();
}

internal record PublishProfile(string ProfilePath, string ProjectPath);
