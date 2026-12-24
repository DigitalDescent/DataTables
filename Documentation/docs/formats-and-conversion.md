# Formats and conversion

Register only the formats your application reads or writes. The file extension selects a reader for an input path and a writer for an output path; matching is case-insensitive.

| Format | Registration method | Extension | Notes |
| --- | --- | --- | --- |
| JSON | `AddJsonSupport()` | `.json` | UTF-8 typed-column document |
| BSON | `AddBsonSupport()` | `.bson` | BSON equivalent of the JSON column document |
| TBL | `AddTblSupport()` | `.tbl` | Supports the TBL column types implemented by the reader and writer |

These registrations are provided by the core `DigitalDescent.DataTables` package. The extension methods are in the `DigitalDescent.DataTables.Formats.Newtonsoft` and `DigitalDescent.DataTables.Formats.Tbl` namespaces.

## JSON document shape

JSON is a typed-column document, not a row-oriented array of objects. Each column has a name, type, and values array:

```json
{
  "columns": [
    { "name": "ID", "type": "uint32", "values": [1, 2] },
    { "name": "DisplayName", "type": "string", "values": ["Health potion", "Mana potion"] },
    { "name": "Price", "type": "single", "values": ["12.5", "18.75"] },
    { "name": "Available", "type": "boolean", "values": [true, false] },
    { "name": "Tag0", "type": "uint32", "values": [10, 10] },
    { "name": "Tag1", "type": "uint32", "values": [20, 30] }
  ]
}
```

Supported column types are `uint32`, `uint64`, `single`, `boolean`, and `string`. `single` and `uint64` values are encoded as invariant strings to preserve their values exactly. Column arrays must have the same number of rows. The type information also preserves the schema for empty tables.

BSON uses the same column-document structure and type handling, encoded as BSON.

## Convert between formats

`IDataTableConverter` converts directly between registered formats without creating a model:

```csharp
var converter = provider.GetRequiredService<IDataTableConverter>();

byte[] bson = converter.Convert("Data/products.json", "Data/products.bson");
File.WriteAllBytes("Data/products.bson", bson);

byte[] json = converter.Convert(
    bson,
    "Data/products.bson",
    "Data/roundtrip.json");
File.WriteAllBytes("Data/roundtrip.json", json);
```

The path overload reads input through the registered `IDataTableSource`. The byte-array overload consumes the supplied bytes and does not read or write files. Both overloads return output bytes; the caller persists them. The input and output filenames provide the format extensions and are not themselves used as destinations by the converter.

For table editing, register a model with `AddTable`, access its records, and write using the desired output extension. See [Getting started](getting-started.md).
