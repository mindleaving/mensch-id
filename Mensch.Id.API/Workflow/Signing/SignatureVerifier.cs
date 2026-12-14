using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Mensch.Id.API.AccessControl;
using Mensch.Id.API.Helpers;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Storage;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Mensch.Id.API.Workflow.Signing;

public class SignatureVerifier
{
    private readonly IReadonlyStore<SigningKey, Guid> signingKeyStore;
    private readonly SignatureTokenIssuer tokenIssuer;

    public SignatureVerifier(
        IReadonlyStore<SigningKey, Guid> signingKeyStore,
        SignatureTokenIssuer tokenIssuer)
    {
        this.signingKeyStore = signingKeyStore;
        this.tokenIssuer = tokenIssuer;
    }

    public async Task<SignatureVerificationResult> Verify(
        Stream data,
        string signatureToken)
    {
        var sha512 = await HashingHelpers.ComputeSha512Hex(data);
        var token = TryReadToken(signatureToken);
        if (token == null)
            return BuildResult(SignatureVerificationStatus.InvalidToken, sha512);
        if (!Guid.TryParse(token.Kid, out var keyId))
            return BuildResult(SignatureVerificationStatus.UnknownKey, sha512);
        var signingKey = await signingKeyStore.GetByIdAsync(keyId);
        if (signingKey == null)
            return BuildResult(SignatureVerificationStatus.UnknownKey, sha512);
        var isSignatureValid = await IsSignatureValid(signatureToken, signingKey);
        if (!isSignatureValid || !IsSubjectMatching(token, signingKey))
            return BuildResult(SignatureVerificationStatus.InvalidSignature, sha512, signingKey);
        var status = DetermineStatus(token, signingKey, sha512);
        return BuildResult(status, sha512, signingKey, token);
    }

    private static JsonWebToken TryReadToken(string signatureToken)
    {
        if (string.IsNullOrWhiteSpace(signatureToken))
            return null;
        try
        {
            return new JsonWebToken(signatureToken.Trim());
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private async Task<bool> IsSignatureValid(
        string signatureToken,
        SigningKey signingKey)
    {
        using var publicKey = ECDsa.Create();
        publicKey.ImportFromPem(signingKey.PublicKeyPem);
        var securityKey = new ECDsaSecurityKey(publicKey)
        {
            KeyId = signingKey.Id.ToString(),
            CryptoProviderFactory = new CryptoProviderFactory
            {
                CacheSignatureProviders = false
            }
        };
        var validationParameters = new TokenValidationParameters
        {
            ValidIssuer = tokenIssuer.GetIssuer(),
            ValidateIssuer = true,
            ValidateAudience = false,
            ValidateLifetime = false,
            RequireExpirationTime = false,
            RequireSignedTokens = true,
            IssuerSigningKey = securityKey,
            ValidAlgorithms = [ SignatureTokenIssuer.Algorithm ]
        };
        var tokenHandler = new JsonWebTokenHandler();
        var validationResult = await tokenHandler.ValidateTokenAsync(signatureToken.Trim(), validationParameters);
        return validationResult.IsValid;
    }

    private static bool IsSubjectMatching(
        JsonWebToken token,
        SigningKey signingKey)
    {
        var subject = GetClaim(token, MenschIdClaimTypes.Subject);
        return subject == signingKey.PersonId;
    }

    private static SignatureVerificationStatus DetermineStatus(
        JsonWebToken token,
        SigningKey signingKey,
        string sha512)
    {
        var signedHash = GetClaim(token, SignatureTokenClaims.Sha512);
        if (!HashingHelpers.IsSameSha512(signedHash, sha512))
            return SignatureVerificationStatus.HashMismatch;
        var isIssuedWithinKeyValidity = SigningKeyProvider.IsValidAt(signingKey, token.IssuedAt);
        if (!isIssuedWithinKeyValidity)
            return SignatureVerificationStatus.OutsideKeyValidity;
        return SignatureVerificationStatus.Valid;
    }

    private static SignatureVerificationResult BuildResult(
        SignatureVerificationStatus status,
        string sha512,
        SigningKey signingKey = null,
        JsonWebToken validatedToken = null)
    {
        return new SignatureVerificationResult
        {
            Status = status,
            Sha512 = sha512,
            KeyId = signingKey?.Id,
            KeyStatus = signingKey?.Status,
            MenschId = validatedToken != null ? signingKey.PersonId : null,
            SignedAt = validatedToken?.IssuedAt,
            SubmitterName = GetClaim(validatedToken, SignatureTokenClaims.SubmitterName),
            Description = GetClaim(validatedToken, SignatureTokenClaims.Description),
            Filename = GetClaim(validatedToken, SignatureTokenClaims.Filename),
            MimeType = GetClaim(validatedToken, SignatureTokenClaims.MimeType)
        };
    }

    private static string GetClaim(
        JsonWebToken token,
        string claimName)
    {
        if (token == null)
            return null;
        return token.TryGetPayloadValue<string>(claimName, out var value) ? value : null;
    }
}
