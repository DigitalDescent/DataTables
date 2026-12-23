namespace DigitalDescent.DataTables;

/// <summary>
/// Static utilities for working with the data tables system.
/// </summary>
internal static class DataTableFileUtils
{
    /// <summary>
    /// Normalizes a file extension to a lowercase, dotless value.
    /// </summary>
    /// <param name="extension">The file extension to normalize.</param>
    /// <returns>The file extension without a leading dot and converted to lowercase invariant culture.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="extension"/> is null, whitespace, or is not a single file extension containing only
    /// letters, digits, hyphens, or underscores.</exception>
    internal static string Normalize(string extension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);
        string key = extension.StartsWith('.') ? extension[1..] : extension;
        if (key.Length == 0 || key.Any(character => !char.IsLetterOrDigit(character) && character != '-' && character != '_'))
            throw new ArgumentException("Expected a single file extension, with or without a leading dot.", nameof(extension));

        return key.ToLowerInvariant();
    }

    /// <summary>
    /// Gets the normalized table format from a file path.
    /// </summary>
    /// <param name="path">The file path containing the table format extension.</param>
    /// <returns>The normalized file extension.</returns>
    /// <exception cref="ArgumentException">Thrown when path is null or whitespace, or when it has no file extension.</exception>
    internal static string FromPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string extension = Path.GetExtension(path);
        if (extension.Length == 0)
            throw new ArgumentException($"Table path '{path}' must have a file extension.", nameof(path));

        return Normalize(extension);
    }
}
