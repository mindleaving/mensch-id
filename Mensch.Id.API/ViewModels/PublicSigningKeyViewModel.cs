using System;
using Mensch.Id.API.Models.Signing;

namespace Mensch.Id.API.ViewModels;

public class PublicSigningKeyViewModel
{
    public required Guid KeyId { get; init; }
    public required string PersonId { get; init; }
    public required SigningKeyStatus Status { get; init; }
    public required DateTime ValidSinceUtc { get; init; }
    public DateTime? ValidUntilUtc { get; init; }
    public required string Algorithm { get; init; }
    public required string PublicKeyPem { get; init; }
}
