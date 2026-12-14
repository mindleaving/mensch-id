using System;
using Mensch.Id.API.Models.Signing;

namespace Mensch.Id.API.Workflow.Signing;

public static class SignatureRequestFactory
{
    public const long MaxDataSize = 16 * 1024 * 1024;
    public const long MaxRequestBodySize = MaxDataSize + 1024 * 1024;
    public const int MaxDescriptionLength = 2000;
    public const int MaxSubmitterNameLength = 200;
    public const int MaxFilenameLength = 255;
    public const int MaxMimeTypeLength = 127;
    public const string AppLinkPrefix = "menschid://signature-request/";
    public const string RequestLinkPath = "/signature-requests/";
    private const string DataIdPrefix = "signature-request-";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(48);

    public static SignatureRequest Create(
        string menschId,
        string submitterName,
        string description,
        string filename,
        string mimeType,
        string sha512,
        long dataSize,
        bool isDataStored,
        DateTime createdTimestamp)
    {
        return new SignatureRequest
        {
            Id = Guid.NewGuid(),
            MenschId = menschId,
            SubmitterName = NormalizeOptional(submitterName),
            Description = description.Trim(),
            Filename = NormalizeOptional(filename),
            MimeType = NormalizeOptional(mimeType),
            Sha512 = sha512,
            DataSize = dataSize,
            IsDataStored = isDataStored,
            State = SignatureRequestState.Pending,
            CreatedTimestamp = createdTimestamp,
            ExpiresAt = createdTimestamp.Add(Lifetime)
        };
    }

    public static string GetDataId(Guid requestId)
    {
        return DataIdPrefix + requestId.ToString("N");
    }

    public static string GetDataIdPrefix()
    {
        return DataIdPrefix;
    }

    public static Guid? ParseDataId(string dataId)
    {
        if (!dataId.StartsWith(DataIdPrefix, StringComparison.Ordinal))
            return null;
        var idPart = dataId.Substring(DataIdPrefix.Length);
        return Guid.TryParseExact(idPart, "N", out var requestId) ? requestId : null;
    }

    public static string BuildAppLink(Guid requestId)
    {
        return AppLinkPrefix + requestId;
    }

    public static string BuildRequestLink(
        string websiteBaseUrl,
        Guid requestId)
    {
        return websiteBaseUrl.TrimEnd('/') + RequestLinkPath + requestId;
    }

    private static string NormalizeOptional(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
