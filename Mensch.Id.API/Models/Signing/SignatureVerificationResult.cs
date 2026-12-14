using System;

namespace Mensch.Id.API.Models.Signing;

public class SignatureVerificationResult
{
    public required SignatureVerificationStatus Status { get; init; }
    public required string Sha512 { get; init; }
    public SigningKeyStatus? KeyStatus { get; init; }
    public Guid? KeyId { get; init; }
    public string MenschId { get; init; }
    public DateTime? SignedAt { get; init; }
    public string SubmitterName { get; init; }
    public string Description { get; init; }
    public string Filename { get; init; }
    public string MimeType { get; init; }
}
