using System;

namespace Mensch.Id.API.Models.Signing;

public class SignatureRequestCreationResponse
{
    public required Guid ChallengeId { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public required string AppLink { get; init; }
    public required string RequestLink { get; init; }
}
