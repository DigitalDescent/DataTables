# Panda3D integration

The optional `DigitalDescent.DataTables.Panda3D` package provides a data source that reads table files through Panda3D's virtual file system.

Install the integration package:

```powershell
dotnet add package DigitalDescent.DataTables.Panda3D
```

Register the `VirtualFileSystem` instance used by your application, then add the Panda3D source and the formats needed by your files:

```csharp
using DigitalDescent.DataTables.Extensions;
using DigitalDescent.DataTables.Formats.Newtonsoft;
using DigitalDescent.DataTables.Panda3D;
using Microsoft.Extensions.DependencyInjection;
using Panda3D.Core;

var services = new ServiceCollection();
services.AddSingleton(virtualFileSystem);
services.AddDataTables()
    .AddJsonSupport()
    .AddPanda3DSource()
    .AddTable<Product>("ram://tables/products.json");
```

Use the virtual-file-system path understood by Panda3D for the table source path. `AddPanda3DSource()` supplies the input source only; you still register the corresponding format reader and writer. The core package's `IDataTableConverter` and table write methods return bytes, so persist output using the storage API appropriate to your application.

See the [`DataTableBuilderExtensions` API](xref:DigitalDescent.DataTables.Panda3D.DataTableBuilderExtensions) for the integration entry point.
