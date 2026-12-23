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
    /// </example>
    /// <param name="services">Collection to register with.</param>
    /// <returns><see cref="DataTableBuilder"/> for configuring the support.</returns>
    public static DataTableBuilder AddDataTables(this IServiceCollection services)
    {
        services.AddSingleton<IDataTableConverter, DataTableConverter>();
        return new DataTableBuilder(services);
    }
}
