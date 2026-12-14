using System.IO;
using System.Linq;

namespace Mensch.Id.API.Helpers;

public static class ViewableContentTypeResolver
{
    private static readonly string[] ViewableContentTypes =
    [
        "application/pdf",
        "text/plain",
        "text/csv",
        "text/markdown",
        "image/png",
        "image/jpeg",
        "image/gif",
        "image/webp"
    ];

    public static string Resolve(
        string mimeType,
        string filename)
    {
        var contentType = !string.IsNullOrWhiteSpace(mimeType)
            ? NormalizeMimeType(mimeType)
            : GetContentTypeFromFilename(filename);
        if (contentType == null)
            return null;
        return ViewableContentTypes.Contains(contentType) ? contentType : null;
    }

    private static string NormalizeMimeType(string mimeType)
    {
        var parameterStart = mimeType.IndexOf(';');
        var baseType = parameterStart >= 0 ? mimeType.Substring(0, parameterStart) : mimeType;
        return baseType.Trim().ToLowerInvariant();
    }

    private static string GetContentTypeFromFilename(string filename)
    {
        if (string.IsNullOrWhiteSpace(filename))
            return null;
        var extension = Path.GetExtension(filename);
        if (string.IsNullOrEmpty(extension))
            return null;
        return MimeHelpers.GetContentTypeFromFileExtension(extension);
    }
}
