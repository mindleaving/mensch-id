using System;
using Mensch.Id.API.Models.Signing;

namespace Mensch.Id.API.ViewModels;

public class SignatureRequestViewModel
{
    public required Guid Id { get; init; }
    public string SubmitterName { get; init; }
    public required string Description { get; init; }
    public string Filename { get; init; }
    public string MimeType { get; init; }
    public required string Sha512 { get; init; }
    public required long DataSize { get; init; }
    public required SignatureRequestState State { get; init; }
    public required DateTime CreatedTimestamp { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public required bool IsViewable { get; init; }
}
