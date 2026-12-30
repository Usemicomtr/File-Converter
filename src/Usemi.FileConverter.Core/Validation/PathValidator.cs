using Usemi.FileConverter.Core.Media;

namespace Usemi.FileConverter.Core.Validation;

public static class PathValidator
{
    public static string BuildOutputPath(
        string inputPath,
        string targetFormat,
        string? outputDirectory = null,
        string? fileNameTemplate = null,
        CollisionPolicy collisionPolicy = CollisionPolicy.Rename)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetFormat);

        var normalizedExt = FormatCatalog.NormalizeExtension(targetFormat);
        var sourceDir = Path.GetDirectoryName(Path.GetFullPath(inputPath)) ?? Environment.CurrentDirectory;
        var targetDir = string.IsNullOrWhiteSpace(outputDirectory)
            ? sourceDir
            : Path.GetFullPath(outputDirectory);

        var baseName = Path.GetFileNameWithoutExtension(inputPath);
        var resolvedName = string.IsNullOrWhiteSpace(fileNameTemplate)
            ? baseName
            : fileNameTemplate
                .Replace("{name}", baseName, StringComparison.OrdinalIgnoreCase)
                .Replace("{ext}", normalizedExt, StringComparison.OrdinalIgnoreCase);

        resolvedName = SanitizeFileName(resolvedName);
        if (string.IsNullOrWhiteSpace(resolvedName))
            resolvedName = baseName;

        var candidate = Path.Combine(targetDir, $"{resolvedName}.{normalizedExt}");

        // Never overwrite the exact source file by default
        var isSameFile = string.Equals(
            Path.GetFullPath(candidate),
            Path.GetFullPath(inputPath),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

        if (isSameFile && collisionPolicy != CollisionPolicy.Overwrite)
        {
            candidate = Path.Combine(targetDir, $"{resolvedName}_converted.{normalizedExt}");
        }

        if (collisionPolicy == CollisionPolicy.Rename && (File.Exists(candidate) || isSameFile))
        {
            var counter = 1;
            string renamed;
            do
            {
                renamed = Path.Combine(targetDir, $"{resolvedName} ({counter}).{normalizedExt}");
                counter++;
            } while (File.Exists(renamed) || string.Equals(
                Path.GetFullPath(renamed),
                Path.GetFullPath(inputPath),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));

            return renamed;
        }

        return candidate;
    }

    public static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        return new string(chars).Trim().TrimEnd('.');
    }

    public static bool HasSufficientDiskSpace(string outputPath, long requiredBytes)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(outputPath));
            if (string.IsNullOrWhiteSpace(root))
                return true;

            var drive = new DriveInfo(root);
            return !drive.IsReady || drive.AvailableFreeSpace > Math.Max(requiredBytes, 1024 * 1024);
        }
        catch
        {
            return true;
        }
    }

    public static string GetTemporaryOutputPath(string finalOutputPath)
    {
        var dir = Path.GetDirectoryName(finalOutputPath) ?? Environment.CurrentDirectory;
        var ext = Path.GetExtension(finalOutputPath);
        var tempName = $".usemi-tmp-{Guid.NewGuid():N}{ext}";
        return Path.Combine(dir, tempName);
    }
}
