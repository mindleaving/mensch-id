using System;

namespace Mensch.Id.API.Models.Signing;

public class SigningKey : IId<Guid>
{
    public required Guid Id { get; init; }
    public required string PersonId { get; init; }
    public required SigningKeyStatus Status { get; set; }
    public required DateTime ValidSinceUtc { get; init; }
    public DateTime? ValidUntilUtc { get; set; }
    public required string PublicKeyPem { get; init; }
    public required byte[] EncryptedPrivateKey { get; init; }
    public required byte[] Nonce { get; init; }
    public required byte[] Tag { get; init; }
}
