#nullable enable
namespace SilentHunter.FileFormats.Extensions;

internal static class ListExtensions
{
    public static int IndexOf<T>(this IList<T> list, Func<T, bool> predicate)
    {
        if (list is null)
        {
            throw new ArgumentNullException(nameof(list));
        }

        if (predicate is null)
        {
            throw new ArgumentNullException(nameof(predicate));
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (predicate(list[i]))
            {
                return i;
            }
        }

        return -1;
    }
}
