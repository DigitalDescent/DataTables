# Getting Started

This guide registers JSON support and a file-backed source, then loads and edits a typed table.

## Install

The core package contains the table abstractions, dependency-injection registration, and the JSON, BSON, and TBL format extensions:

```powershell
dotnet add package DigitalDescent.DataTables
```

## Register and load a table

Create a model with public fields that correspond to the table columns. The `Product` model and sample data below are also available in the [example application](example.md).

```csharp
using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Extensions;
using DigitalDescent.DataTables.Formats.Newtonsoft;
using DigitalDescent.DataTables.Formats.Tbl;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddDataTables()
    .AddJsonSupport()
    .AddBsonSupport()
    .AddTblSupport()
    .AddSource<FileDataTableSource>()
    .AddTable<Product>("Data/products.json");

using var provider = services.BuildServiceProvider();
var table = provider.GetRequiredService<IDataTable<Product>>();

foreach (Product product in table.Entries)
    Console.WriteLine($"{product.ID}: {product.Name}");

Product? selected = table.GetEntry(1);
if (selected is not null)
    selected.Name = "Updated product";

byte[] output = table.Write("Data/products.tbl");
File.WriteAllBytes("Data/products.tbl", output);

public sealed class Product
{
    public uint ID;
    public string Name = "";
}

public sealed class FileDataTableSource : IDataTableSource
{
    public byte[] Read(string path) => File.ReadAllBytes(path);
}
```

`AddTable` selects the reader from the source path extension. `Write(outputPath)` selects the writer from the destination extension. Both paths must use extensions whose formats have been registered.

The source is read only when the table is first accessed. `Entries`, `GetEntry`, and `Write` trigger loading. `Write` returns encoded bytes; it does not persist the file, so the example saves the result using `File.WriteAllBytes`.

By default, the model needs one `ID` field mapped to an unsigned 32-bit or 64-bit identifier or an enum. To use a different key, pass a selector:

```csharp
.AddTable<Product>("Data/products.json", product => product.ProductNumber)
```

The selector returns `ulong`. See [Model mapping](model-mapping.md) for field and array rules.

## Read from an existing source

Provide any class implementing `IDataTableSource` to control how table bytes are loaded. The file-backed implementation above uses `File.ReadAllBytes`; applications can instead resolve paths through their own storage system. For Panda3D's virtual file system, see [Panda3D integration](panda3d.md).

## Next steps

- [Formats and conversion](formats-and-conversion.md) explains the built-in formats and model-free conversion.
- [Custom integrations](custom-integrations.md) describes the reader/writer/source interfaces.
- Browse the [API reference](../api/index.md) for all public APIs.