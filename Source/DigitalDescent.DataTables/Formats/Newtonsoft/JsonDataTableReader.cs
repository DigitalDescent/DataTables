using DigitalDescent.DataTables.Abstractions;
using Newtonsoft.Json;
using System.Text;

namespace DigitalDescent.DataTables.Formats.Newtonsoft;

/// <summary>
/// Reads UTF-8 JSON typed column documents without binding record models.
/// </summary>
internal sealed class JsonDataTableReader : IDataTableReader
{
    /// <inheritdoc />
    public IReadOnlyDictionary<string, Array> Read(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        using var stream = new MemoryStream(bytes, writable: false);
        using var text = new StreamReader(stream, new UTF8Encoding(false, true));
        using var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None };
        return JsonColumnDocument.Read(reader);
    }
}
