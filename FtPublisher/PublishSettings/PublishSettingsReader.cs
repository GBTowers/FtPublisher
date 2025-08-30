using System.IO;
using System.Xml.Linq;
using CoreMachine.Result;
using FtPublisher.Utils;

namespace FtPublisher.PublishSettings;

internal sealed record FtpPublishSettings
{
	public string? UserName { get; set; }
	public string? Password { get; set; }
	public string? PublishUrl { get; set; }
};

internal sealed class PublishSettingsReader
{
	private const string ProfileFilter = "publishProfile";
	private const string MethodFilter = "publishMethod";
	private const string Ftp = "FTP";

	private static Result<XElement, Error> GetPublishProfile(string filePath)
	{
		if (!File.Exists(filePath)) return new Error("File.Missing", "File does not exists");

		XDocument document = XDocument.Load(filePath);

		XNamespace? xNamespace = document.Root?.Name.Namespace;

		if (xNamespace is null) return new Error("XML.Format.Namespace", "Could not get namespace for document");


		return document.Descendants(xNamespace.GetName(ProfileFilter))
		               .TryGetSingle(e => e.Attribute(MethodFilter) is { Value: Ftp });
	}

	public static Result<FtpPublishSettings, Error> GetFtpPublishSettings(string filePath)
		=> GetPublishProfile(filePath)
			.Bind<FtpPublishSettings>(static profile =>
			{
				var settings = new FtpPublishSettings();
				foreach (XAttribute attribute in profile.Attributes())
					switch (attribute.Name.LocalName)
					{
						case "userName":   settings.UserName = attribute.Value; break;
						case "userPWD":    settings.Password = attribute.Value; break;
						case "publishUrl": settings.PublishUrl = attribute.Value; break;
						default:           continue;
					}

				if (settings.Password is null)
					return new Error("Publish.Settings.MissingPassword", "Missing password in file.");

				if (settings.UserName is null)
					return new Error("Publish.Settings.MissingUserName", "Missing user name in file.");

				if (settings.PublishUrl is null)
					return new Error("Publish.Settings.MissingPublishUrl", "Missing publish url in file.");

				return settings;
			});
}

public record Error(string Code, string Message, Error? InnerError = null)
{
	public Error Wrap(string code, string message) => new(code, message, InnerError: this);

	public UserError WrapForUser(string message)
		=> this as UserError ?? new UserError(Code, message, InnerError: this);
}

public record UserError(string Code, string Message, Error? InnerError = null) : Error(Code, Message, InnerError);
