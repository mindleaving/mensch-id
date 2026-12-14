using System;
using Mensch.Id.API.Models.ExternalServices;

namespace Mensch.Id.API.Models.Signing;

public class SignatureRequestResult
{
    public required Guid ChallengeId { get; init; }
    public required ServiceChallengeResultStatus Status { get; init; }
    public required SignatureRequestState State { get; init; }
    public required DateTime ExpiresAt { get; init; }
    public string SignatureToken { get; init; }
}
