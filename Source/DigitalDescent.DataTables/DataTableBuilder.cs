using DigitalDescent.DataTables.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalDescent.DataTables;

/// <summary>
/// Registers formats by file extension. Table paths select readers and output paths select writers.
/// Extensions are case-insensitive and may be registered with or without a leading dot.
/// </summary>
/// <param name="services">The service collection to configure.</param>
public sealed class DataTableBuilder(IServiceCollection services)
{
    /// <summary>
    /// Registers a format's reader and writer for a file extension.
    /// </summary>
    /// <typeparam name="TReader">The reader implementation.</typeparam>
    /// <typeparam name="TWriter">The writer implementation.</typeparam>
    /// <param name="extension">The extension, such as json or .json.</param>
    /// <returns>The same builder for chaining.</returns>
    public DataTableBuilder AddFormat<TReader, TWriter>(string extension)
        where TReader : class, IDataTableReader
        where TWriter : class, IDataTableWriter
    {
        string key = DataTableFileUtils.Normalize(extension);
        services.AddKeyedSingleton<IDataTableWriter, TWriter>(key);
        services.AddKeyedSingleton<IDataTableReader, TReader>(key);
        return this;
    }

    /// <summary>
    /// Registers the source used to load table files.
    /// </summary>
    /// <typeparam name="TSource">The source implementation.</typeparam>
    /// <returns>The same builder for chaining.</returns>
    public DataTableBuilder AddSource<TSource>() where TSource : class, IDataTableSource
    {
        services.AddSingleton<IDataTableSource, TSource>();
        return this;
    }

    /// <summary>
    /// Registers a lazy table whose reader is selected from the source path's extension.
    /// </summary>
    /// <typeparam name="T">The record type.</typeparam>
    /// <param name="path">The source filename, including its extension.</param>
    /// <param name="getId">An optional identifier selector.</param>
    /// <returns>The service collection.</returns>
    public IServiceCollection AddTable<T>(string path, Func<T, ulong>? getId = null)
        where T : class, new() => services.AddSingleton<IDataTable<T>, DataTable<T>>(provider =>
        {
            var source = provider.GetRequiredService<IDataTableSource>();
            return new DataTable<T>(source, provider, path, getId);
        });
}
