using System.Text;

// The rules for course files: which types an instructor may upload, how big they may be, and a safe blob name.
// The Functions project compiles this same file, for MaxBytes.
public static class CourseFileRules
{
    // 2 GB, for a long lesson video.
    public const long MaxBytes = 2L * 1024 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".mp4"] = "video/mp4",
        [".pdf"] = "application/pdf",
        [".zip"] = "application/zip"
    };

    // Null when the request is allowed, otherwise the reason why it isn't.
    public static string? Validate(UploadRequest request)
    {
        var extension = Path.GetExtension(request.FileName);
        if (!AllowedTypes.TryGetValue(extension, out var expectedType))
        {
            return "Only mp4, pdf and zip files can be uploaded.";
        }

        if (!string.Equals(request.ContentType, expectedType, StringComparison.OrdinalIgnoreCase)
            && !(extension.Equals(".zip", StringComparison.OrdinalIgnoreCase) && request.ContentType == "application/x-zip-compressed"))
        {
            return $"A {extension} file must have the content type {expectedType}.";
        }

        if (request.SizeBytes <= 0 || request.SizeBytes > MaxBytes)
        {
            return "A file must be larger than 0 bytes, and no larger than 2 GB.";
        }

        return null;
    }

    // A file name that's safe inside a blob name: no folders, lowercase, letters, digits, dots and dashes only.
    public static string SafeName(string fileName)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/')).ToLowerInvariant();
        var builder = new StringBuilder();
        foreach (var character in name)
        {
            if (char.IsAsciiLetterOrDigit(character) || character == '.' || character == '-')
            {
                builder.Append(character);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        var safe = builder.ToString().Replace("-.", ".").Trim('-', '.');
        return safe.Length == 0 ? "file" : safe;
    }
}

// What the staff page sends before an upload: the file's name, its content type and its size.
public record UploadRequest(string FileName, string ContentType, long SizeBytes);
