using System;

namespace Mensch.Id.API.Models.Signing;

public class SignatureRequest : IId<Guid>
{
    public required Guid Id { get; init; }
    public required string MenschId { get; init; }
    public string SubmitterName { get; init; }
    public required string Description { get; init; }
    public string Filename { get; init; }
    public string MimeType { get; init; }
    public required string Sha512 { get; init; }
    public required long DataSize { get; init; }
    public required bool IsDataStored { get; set; }
    public required SignatureRequestState State { get; set; }
    public required DateTime CreatedTimestamp { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public DateTime? AnsweredTimestamp { get; set; }
    public Guid? SigningKeyId { get; set; }
    public string SignatureToken { get; set; }
}
