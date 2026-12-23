<p align="center">
  <img src="https://github.com/DigitalDescent/.github/raw/main/profile/assets/digital-descent-logo.png" alt="Digital Descent" width="560" />
</p>

<h1 align="center">Digital Descent Data Tables</h1>

<p align="center">
  <strong>An open source cross engine way of talking about asset database tables</strong>
</p>

Digital Descent Data Tables provides a format-independent way to load, query, edit, and write typed data tables. Built-in formats include DTBL, JSON, and BSON; applications can also register their own formats.

## Getting started

Install the NuGet package:

```powershell
dotnet add package DigitalDescent.DataTables
```

Register the formats your application needs, a source for reading bytes, and a table model using a dependency injection container such as `Microsoft.Extensions.DependencyInjection`. The input file extension selects the reader; output extensions select writers.

```csharp
using DigitalDescent.DataTables.Abstractions;
using DigitalDescent.DataTables.Extensions;
using DigitalDescent.DataTables.Formats.Dtbl;
using DigitalDescent.DataTables.Formats.Newtonsoft;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddDataTables()
    .AddJsonSupport()
    .AddDtblSupport()
    .AddBsonSupport()
    .AddSource<FileDataTableSource>()
    .AddTable<Product>("products.json");

using var provider = services.BuildServiceProvider();
var table = provider.GetRequiredService<IDataTable<Product>>();

foreach (Product product in table.Entries)
    Console.WriteLine($"{product.ID}: {product.Name}");

Product? selected = table.GetEntry(1);
if (selected is not null)
    selected.Name = "Updated product";

File.WriteAllBytes("products.dtbl", table.Write("products.dtbl"));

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

Tables load lazily. Models use public fields, and the `ID` field is used for lookup by default. Use `DataTableColumnAttribute` to map a field to a different column name and `DataTableFieldArrayAttribute` for fixed-length arrays. An ID selector can also be supplied to `AddTable`.

## Converting formats

`IDataTableConverter` converts between registered formats without requiring a model. It selects formats from the input and output extensions, which are case-insensitive. The source-backed overload reads through the registered `IDataTableSource`:

```csharp
var converter = provider.GetRequiredService<IDataTableConverter>();
byte[] bson = converter.Convert("products.dtbl", "products.bson");
File.WriteAllBytes("products.bson", bson);

byte[] json = converter.Convert(bson, "products.bson", "products.json");
File.WriteAllBytes("converted.json", json);
```

The byte-array overload does not read or write files. Both conversion overloads and `IDataTable.Write` return bytes; the caller is responsible for persisting them. JSON uses a typed-column document rather than an array of rows, preserving the schema even for empty tables.

Register custom `IDataTableReader` and `IDataTableWriter` implementations with `AddFormat<TReader, TWriter>("extension")`. Readers and writers exchange field dictionaries, so formats can be combined independently.

## Example and development

Run the [example project](Examples/DigitalDescent.DataTables.Example/README.md) to load JSON, edit a record, and convert between DTBL, BSON, and JSON:

```powershell
dotnet run --project .\Examples\DigitalDescent.DataTables.Example\DigitalDescent.DataTables.Example.csproj
```

Build and test the solution with `dotnet build` and `dotnet test` from the repository root.

## Copyright and license

Copyright (c) 2026 Digital Descent. Licensed under the [BSD 3-Clause License](LICENSE).
