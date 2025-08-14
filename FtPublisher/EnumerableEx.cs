namespace FtPublisher;

public static class EnumerableEx
{
	public static string JoinString(this IEnumerable<string> source, string separator = ", ")
		=> string.Join(separator, source);
}
