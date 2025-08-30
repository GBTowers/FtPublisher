using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CoreMachine.Result;
using FtPublisher.PublishSettings;

namespace FtPublisher.Utils;

public static class EnumerableErrors
{
	public static readonly Error MultipleMatchInSingle =
		new Error("Enumerable.Single.MultipleMatch", "Multiple matches where found");

	public static readonly Error ItemNotFound = new Error("Enumerable.Filter.NotFound", "Item not found in source");
}

public static class EnumerableEx
{
//	public static string JoinString(this IEnumerable<string> source, string separator = ", ")
//		=> string.Join(separator, source);

	public static string JoinString(this IEnumerable<string?> source, string separator = ", ")
		=> string.Join(separator, source);


	public static Result<TSource, Error> TryGetSingle<TSource>(
		this IEnumerable<TSource> source,
		Func<TSource, bool> predicate)
	{
		ArgumentNullException.ThrowIfNull(source);
		ArgumentNullException.ThrowIfNull(predicate);

		// ReSharper disable once PossibleMultipleEnumeration
		if (source.TryGetSpan(out ReadOnlySpan<TSource> span))
			for (int i = 0; i < span.Length; i++)
			{
				TSource result = span[i];
				if (!predicate(result)) continue;

				for (i++; (uint)i < (uint)span.Length; i++)
					if (predicate(span[i]))
						return EnumerableErrors.MultipleMatchInSingle;

				return result;
			}
		else
		{
			// ReSharper disable once PossibleMultipleEnumeration
			using IEnumerator<TSource> e = source.GetEnumerator();

			while (e.MoveNext())
			{
				TSource result = e.Current;
				if (!predicate(result)) continue;

				while (e.MoveNext())
					if (predicate(e.Current))
						return EnumerableErrors.MultipleMatchInSingle;

				return result;
			}
		}

		return EnumerableErrors.ItemNotFound;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)] // fast type checks that don't add a lot of overhead
	private static bool TryGetSpan<TSource>(this IEnumerable<TSource> source, out ReadOnlySpan<TSource> span)
	{
		// Use `GetType() == typeof(...)` rather than `is` to avoid cast helpers.  This is measurably cheaper
		// but does mean we could end up missing some rare cases where we could get a span but don't (e.g. a uint[]
		// masquerading as an int[]).  That's an acceptable tradeoff.  The Unsafe usage is only after we've
		// validated the exact type; this could be changed to a cast in the future if the JIT starts to recognize it.
		// We only pay the comparison/branching costs here for super common types we expect to be used frequently
		// with LINQ methods.

		var result = true;
		if (source.GetType() == typeof(TSource[]))
			span = Unsafe.As<TSource[]>(source);
		else if (source.GetType() == typeof(List<TSource>))
			span = CollectionsMarshal.AsSpan(Unsafe.As<List<TSource>>(source));
		else
		{
			span = default;
			result = false;
		}

		return result;
	}
}
