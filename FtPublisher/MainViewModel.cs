using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;

namespace FtPublisher;

internal sealed partial class MainViewModel : ObservableObject
{
	private const string DotnetProjectExtension = ".csproj";

	private readonly IPowerShellClient _powerShellClient;

	[ObservableProperty] private ObservableCollection<string?> _shellOutput = [];
	[ObservableProperty, NotifyCanExecuteChangedFor(nameof(ExecuteShellCommand))] private string? _filePath;

	public MainViewModel(IPowerShellClient powerShellClient) => _powerShellClient = powerShellClient;

	private bool CanExecuteShell
		=> FilePath is { Length: > 0 } && FilePath.EndsWith(DotnetProjectExtension) && File.Exists(FilePath);

	[RelayCommand(CanExecute = nameof(CanExecuteShell))]
	private async Task ExecuteShell()
	{
		if (FilePath is null) return;

		ShellOutput.Clear();

		await foreach (string? str in _powerShellClient.DotnetBuild(FilePath)) ShellOutput.Add(str);
	}

	[RelayCommand]
	private void SelectFile()
	{
		var dialog = new OpenFileDialog
		{
			FileName = "project",
			DefaultExt = DotnetProjectExtension,
			Filter = "Dotnet project (.csproj)|*.csproj"
		};

		bool? result = dialog.ShowDialog();

		if (result is true) FilePath = dialog.FileName;
	}
}
