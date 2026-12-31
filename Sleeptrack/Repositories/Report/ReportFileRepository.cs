namespace Sleeptrack.Repositories
{
    /// <summary>Stockage des PDF des rapports.</summary>
    public sealed class ReportFileRepository : IReportFileRepository
    {
        private readonly string _root;

        public ReportFileRepository(string rootDirectory)
        {
            _root = Path.GetFullPath(rootDirectory);
        }

        public async Task SaveAsync(string relativePath, byte[] content)
        {
            var path = ResolvePath(relativePath)
                ?? throw new ArgumentException("Invalid report file path.", nameof(relativePath));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllBytesAsync(temporaryPath, content);
                File.Move(temporaryPath, path, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    try
                    {
                        File.Delete(temporaryPath);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
        }

        public async Task<byte[]?> ReadAsync(string relativePath)
        {
            var path = ResolvePath(relativePath);
            if (path is null || !File.Exists(path))
            {
                return null;
            }

            return await File.ReadAllBytesAsync(path);
        }

        public Task DeleteDirectoryAsync(string relativeDirectory)
        {
            var path = ResolvePath(relativeDirectory)
                ?? throw new ArgumentException("Invalid report directory.", nameof(relativeDirectory));
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }

            return Task.CompletedTask;
        }

        private string? ResolvePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            var path = Path.GetFullPath(Path.Combine(_root, relativePath));
            var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar)
                ? _root
                : _root + Path.DirectorySeparatorChar;
            var comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            return path.StartsWith(rootWithSeparator, comparison) ? path : null;
        }
    }
}
