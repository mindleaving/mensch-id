namespace Mensch.Id.API.Models.Signing;

public enum SignatureVerificationStatus
{
    Valid = 1,
    InvalidToken = 2,
    UnknownKey = 3,
    InvalidSignature = 4,
    HashMismatch = 5,
    OutsideKeyValidity = 6
}
