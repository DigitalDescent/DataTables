using DigitalDescent.DataTables.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace DigitalDescent.DataTables.Extensions;

/// <summary>
/// Static extension methods for <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds support for <see cref="IDataTable{T}"/>s into a <see cref="IServiceCollection"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// services.AddDataTables().AddJsonSupport().AddDtblSupport();
    /// // Inject IDataTableConverter, then convert using filenames:
    /// // converter.Convert(bytes, "input.dtbl", "output.json");
    /// // Persist the returned bytes using the application's storage implementation.
    /// </code>
    /// </example>
    /// <param name="services">Collection to register with.</param>
    /// <returns><see cref="DataTableBuilder"/> for configuring the support.</returns>
    public static DataTableBuilder AddDataTables(this IServiceCollection services)
    {
        services.AddSingleton<IDataTableConverter, DataTableConverter>();
        return new DataTableBuilder(services);
    }
}
