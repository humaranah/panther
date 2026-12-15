namespace Panther.Core.ViewModels;

internal static class DurationFormat
{
    /// <summary>"m:ss", or "h:mm:ss" from one hour on.</summary>
    public static string Format(TimeSpan duration) => duration.TotalHours >= 1
        ? $"{(int)duration.TotalHours}:{duration.Minutes:D2}:{duration.Seconds:D2}"
        : $"{duration.Minutes}:{duration.Seconds:D2}";
}
