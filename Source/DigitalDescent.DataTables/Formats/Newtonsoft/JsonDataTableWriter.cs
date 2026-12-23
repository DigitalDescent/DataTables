using System.Globalization;
using System.Text;
using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Formats.Newtonsoft;
using Newtonsoft.Json;

namespace DigitalDescent.DataTables.Formats.Newtonsoft;

/// <summary>
/// Writes UTF-8 JSON typed column documents, retaining schema for empty columns.
/// </summary>
/// <remarks>
/// Each column has name, type, and values properties. Single-precision numbers and
/// unsigned 64-bit integers use invariant strings to preserve their values exactly.
/// </remarks>
internal sealed class JsonDataTableWriter : IDataTableWriter
{
    /// <inheritdoc />
    public byte[] Write(IReadOnlyDictionary<string, Array> fields)
    {
        var document = JsonColumnDocument.Write(fields);
        using var text = new StringWriter(CultureInfo.InvariantCulture);
        using var writer = new JsonTextWriter(text) { Formatting = Formatting.Indented };
        document.WriteTo(writer);
        writer.Flush();
        return Encoding.UTF8.GetBytes(text.ToString());
    }
}
