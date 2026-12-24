# Introduction

Digital Descent Data Tables provides a format-independent way to work with game database tables in .NET. It reads a file into typed record models, lets the application query and edit those records, and writes the result in a registered output format.

## How it fits together

- **Models** describe the columns your application uses. Public fields map to table columns; attributes support renamed columns and fixed-length column groups.
- **Readers and writers** translate files to and from a shared dictionary of column names and typed arrays. Input and output formats can be selected independently.
- **Sources** provide the file bytes. The core library includes the `IDataTableSource` abstraction so applications can read from disk, archives, or other storage.
- **Dependency injection** registers formats, sources, tables, and a model-free converter through `IServiceCollection`.

Tables registered through `AddTable` load lazily on first access. Once loaded, records are available in table order through `Entries` and by identifier through `GetEntry`.

## Included formats

The core package includes support for:

| Format | Registration | Extension |
| --- | --- | --- |
| JSON typed-column document | `AddJsonSupport()` | `.json` |
| BSON typed-column document | `AddBsonSupport()` | `.bson` |
| TBL | `AddTblSupport()` | `.tbl` |

JSON and BSON share the same typed-column document shape. TBL support handles the native column types implemented by this library. See [Formats and conversion](formats-and-conversion.md) for details.

An optional `DigitalDescent.DataTables.Panda3D` package adds a source backed by Panda3D's virtual file system; see [Panda3D integration](panda3d.md).

## Requirements

Install the core NuGet package, then follow [Getting started](getting-started.md) for a complete registration and loading example.