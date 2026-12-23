# Data table example

Run from the repository root with the .NET 10 SDK or later:

```powershell
dotnet run --project .\Examples\DigitalDescent.DataTables.Example\DigitalDescent.DataTables.Example.csproj
```

Alternatively, select this project as the startup project in Visual Studio and run it.

The console application:

1. Registers JSON, BSON, and DTBL support with DI, plus a file-backed source.
2. Lazily loads the bundled `Data\products.json` as `IDataTable<Product>`.
3. Looks up a product by ID and edits its price and array values.
4. Writes the edited table to DTBL, converts DTBL to BSON, then BSON to JSON.
5. Reloads all three outputs and verifies every record and field.

Readers and writers are selected from the input and output file extensions; no concrete format implementation is referenced. The model demonstrates a renamed column and a fixed-length field array.

`Write` and `Convert` return bytes; the example explicitly persists them with `File.WriteAllBytes`. Generated files go in `Output` beside the executable (normally under `bin\Debug\net10.0`), not over the bundled input. Running again replaces only these generated example files.

JSON uses the library's typed-column document, not a row-oriented JSON array. Type metadata preserves the schema of empty tables; `single` and `uint64` values use invariant strings.
