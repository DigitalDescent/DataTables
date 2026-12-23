using DigitalDescent.DataTables.Abstractions;
using Panda3D.Core;

namespace DigitalDescent.DataTables.Panda3D;

/// <summary>
/// <see cref="IDataTableSource"/> implementation that reads from Panda3D's virtual file system.
/// </summary>
/// <param name="vfs">Virtual file system to use.</param>
internal sealed class VirtualFileSystemSource(VirtualFileSystem vfs) : IDataTableSource
{
    private static readonly object _lock = new();

    /// <inheritdoc cref="IDataTableSource.Read(string)"/>
    public byte[] Read(string path)
    {
        lock (_lock)
        {
            using var filename = Filename.FromOsSpecific(path);
            using var file = vfs.GetFile(filename);

            if (file is null || !file.IsRegularFile())
                throw new FileNotFoundException($"Failed to find data table file '{path}'");

            using var input = vfs.OpenReadFile(filename, false);
            if (input is null)
                throw new IOException($"Failed to open data table file '{path}' for reading");

            using var output = new MemoryStream();
            input.CopyTo(output);
            if (output.Length != file.GetFileSize())
                throw new InvalidDataException($"Failed to read data table file '{path}' (expected {file.GetFileSize()} bytes, got {output.Length})");

            return output.ToArray();
        }
    }
}

