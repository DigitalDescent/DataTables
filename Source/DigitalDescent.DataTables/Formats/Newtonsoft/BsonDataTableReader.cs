using DigitalDescent.DataTables.Abstractions;
using Newtonsoft.Json.Bson;

namespace DigitalDescent.DataTables.Formats.Newtonsoft;

/// <summary>
/// BSON Data implementation of the <see cref="IDataTableReader"/> interface.
/// </summary>
internal sealed class BsonDataTableReader : IDataTableReader
{
    /// <inheritdoc cref="IDataTableReader.Read(byte[])"/>
    public IReadOnlyDictionary<string, Array> Read(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = new BsonDataReader(stream);

        var fields = JsonColumnDocument.Read(reader);
        if (stream.Position != stream.Length)
            throw new InvalidDataException("Unexpected content after the BSON column document.");

        return fields;
    }
}
