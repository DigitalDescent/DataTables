using Microsoft.Extensions.DependencyInjection;
using Panda3D.DataTables.Abstractions;

namespace Panda3D.DataTables.Extensions;

/// <summary>
/// Static extension methods for <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the required components for using data tables in the service collection.
    /// </summary>
    /// <remarks><see cref="IDataTableSource"/> to use</remarks>
    /// <typeparam name="TSource">The type that implements the data table source.</typeparam>
    /// <param name="services">The service collection to add the data table source to.</param>
    /// <returns>Same service collection for chaining calls.</returns>
    public static IServiceCollection AddDataTables<TSource>(this IServiceCollection services)
        where TSource : class, IDataTableSource
    {
        services.AddSingleton<IDataTableSource, TSource>();
        return services;
    }

    /// <summary>
    /// Adds a <see cref="IDataTable"/> of the specified type to the service collection.
    /// </summary>
    /// <typeparam name="T">The type of record stored in the data table.</typeparam>
    /// <param name="services">The service collection to add the data table to.</param>
    /// <param name="path">The path used by the data table.</param>
    /// <returns>Same service collection for chaining calls.</returns>
    public static IServiceCollection AddDataTable<T>(this IServiceCollection services, string path)
        where T : class, new() => services.AddSingleton<IDataTable<T>, DataTable<T>>(provider =>
        {
            var source = provider.GetRequiredService<IDataTableSource>();
            return new DataTable<T>(source, path);
        });
}
