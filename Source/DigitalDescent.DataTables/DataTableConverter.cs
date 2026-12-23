using DigitalDescent.DataTables.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalDescent.DataTables;

/// <inheritdoc cref="IDataTableConverter"/>
internal sealed class DataTableConverter(IServiceProvider provider) : IDataTableConverter
{
    /// <inheritdoc cref="IDataTableConverter.Convert(string, string)"/>
    public byte[] Convert(string inputPath, string outputPath)
    {
        var reader = provider.GetRequiredKeyedService<IDataTableReader>(DataTableFileUtils.FromPath(inputPath));
        var writer = provider.GetRequiredKeyedService<IDataTableWriter>(DataTableFileUtils.FromPath(outputPath));
        var source = provider.GetRequiredService<IDataTableSource>();
        return writer.Write(reader.Read(source.Read(inputPath)));
    }

    /// <inheritdoc cref="IDataTableConverter.Convert(byte[], string, string)"/>
    public byte[] Convert(byte[] bytes, string inputPath, string outputPath)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        var reader = provider.GetRequiredKeyedService<IDataTableReader>(DataTableFileUtils.FromPath(inputPath));
        var writer = provider.GetRequiredKeyedService<IDataTableWriter>(DataTableFileUtils.FromPath(outputPath));
        return writer.Write(reader.Read(bytes));
    }
}
