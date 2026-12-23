using DigitalDescent.DataTables.Abstractions;

namespace DigitalDescent.DataTables.Example;

public sealed class FileDataTableSource : IDataTableSource
{
    public byte[] Read(string path) => File.ReadAllBytes(path);
}
