namespace CTRMate.Web.Services;

public sealed class ApiException(string message, IReadOnlyDictionary<string, string[]>? errors = null) : Exception(message)
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors ?? new Dictionary<string, string[]>();

    /// <summary>The main message plus every field error, for a snackbar.</summary>
    public string FullMessage =>
        Errors.Count == 0 ? Message : $"{Message} {string.Join(" ", Errors.SelectMany(e => e.Value))}";
}
