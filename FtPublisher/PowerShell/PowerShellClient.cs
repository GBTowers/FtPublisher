using System.Management.Automation;
using System.Threading.Channels;

namespace FtPublisher.PowerShell;

internal interface IPowerShellClient
{
	IAsyncEnumerable<string?> DotnetBuild(string filePath);
}

internal sealed class PowerShellClient : IPowerShellClient
{
	public async IAsyncEnumerable<string?> DotnetBuild(string filePath)
	{
		using var shell = System.Management.Automation.PowerShell.Create();

		shell.AddCommand("dotnet").AddArgument("publish").AddArgument(filePath);

		await foreach (string? se in shell.StreamInvocation()) yield return se;
	}
}

public static class PowerShellEx
{
	public static async IAsyncEnumerable<string?> StreamInvocation(this System.Management.Automation.PowerShell shell)
	{
		var channel = Channel.CreateUnbounded<string?>(new UnboundedChannelOptions
		{
			SingleReader = true,
			SingleWriter = true,
			AllowSynchronousContinuations = false
		});

		var outputList = new PSDataCollection<string>();


		shell.InvocationStateChanged += ShellInvocationChanged;
		outputList.DataAdded += DataAdded;

		shell.BeginInvoke<PSObject, string>(input: null, outputList);

		await foreach (string? message in channel.Reader.ReadAllAsync()) yield return message;

		yield break;

		void ShellInvocationChanged(object? sender, PSInvocationStateChangedEventArgs args)
		{
			if (args.InvocationStateInfo.State is not (PSInvocationState.Stopped
			 or PSInvocationState.Completed
			 or PSInvocationState.Failed
			 or PSInvocationState.Disconnected))
				return;

			channel.Writer.Complete(args.InvocationStateInfo.Reason);

			if (sender is not System.Management.Automation.PowerShell ps) return;

			ps.InvocationStateChanged -= ShellInvocationChanged;
			outputList.DataAdded -= DataAdded;
		}

		void DataAdded(object? sender, DataAddedEventArgs args)
		{
			var collection = sender as PSDataCollection<string>;
			channel.Writer.TryWrite(collection?[args.Index]);
		}
	}
}
