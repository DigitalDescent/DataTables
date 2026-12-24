# Custom integrations

The built-in formats use three small abstractions so storage and file formats can be replaced independently.

## Data sources

Implement `IDataTableSource` when table bytes do not come from ordinary file paths:

```csharp
using DigitalDescent.DataTables.Abstractions;

public sealed class MyDataTableSource : IDataTableSource
{
    public byte[] Read(string path) => File.ReadAllBytes(path);
}
```

Replace the file read with your storage lookup as needed. Register the source with `AddSource<TSource>()`. It receives the path passed to `AddTable` or to the path-based converter overload.

## Readers and writers

An `IDataTableReader` turns encoded bytes into `IReadOnlyDictionary<string, Array>`. An `IDataTableWriter` encodes that same column dictionary as bytes. The dictionaries must contain one one-dimensional array per column, with matching row counts.

Register a reader/writer pair against a file extension:

```csharp
services.AddDataTables()
    .AddFormat<MyReader, MyWriter>("custom")
    .AddSource<MyDataTableSource>()
    .AddTable<Product>("Data/products.custom");
```

Extensions may be registered with or without a leading period and are matched case-insensitively. A table can be read using one registered format and written using another. The built-in implementations provide examples of column readers and writers; see [Formats and conversion](formats-and-conversion.md).

For method signatures and additional API details, see [`IDataTableSource`](xref:DigitalDescent.DataTables.Abstractions.IDataTableSource), [`IDataTableReader`](xref:DigitalDescent.DataTables.Abstractions.IDataTableReader), and [`IDataTableWriter`](xref:DigitalDescent.DataTables.Abstractions.IDataTableWriter).
