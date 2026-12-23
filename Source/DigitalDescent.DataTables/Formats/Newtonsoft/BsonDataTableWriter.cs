using DigitalDescent.DataTables.Abstractions;
using Newtonsoft.Json.Bson;

namespace DigitalDescent.DataTables.Formats.Newtonsoft;

/// <summary>
/// BSON data implementation of the <see cref="IDataTableWriter"/> interface.
/// </summary>
internal sealed class BsonDataTableWriter : IDataTableWriter
{
    /// <inheritdoc cref="IDataTableWriter.Write(IReadOnlyDictionary{string, Array})"/>
    public byte[] Write(IReadOnlyDictionary<string, Array> fields)
    {
        var document = JsonColumnDocument.Write(fields);
        using var stream = new MemoryStream();
        using var writer = new BsonDataWriter(stream) { CloseOutput = false };

        document.WriteTo(writer);
        writer.Flush();
        return stream.ToArray();
    }
}
