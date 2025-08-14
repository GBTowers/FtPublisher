using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;

namespace FtPublisher;

internal sealed partial class MainViewModel : ObservableObject
{
	private readonly IExecutePowerShell _executePowerShell;
	[ObservableProperty] private string? _shellOutput;
	[ObservableProperty] private string? _filePath;

	public MainViewModel(IExecutePowerShell executePowerShell) => _executePowerShell = executePowerShell;

	[RelayCommand]
	private async Task ExecuteShell()
	{
		if (FilePath is null) return;

		ShellOutput = await _executePowerShell.Execute(FilePath);
	}

	[RelayCommand]
	private void SelectFile()
	{
		var dialog = new OpenFileDialog
		{
			FileName = "project",
			DefaultExt = ".csproj",
			Filter = "Dotnet project (.csproj)|*.csproj"
		};

		bool? result = dialog.ShowDialog();

		if (result is true) FilePath = dialog.FileName;
	}
}
