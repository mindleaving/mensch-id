using System;
using System.Collections.Generic;
using Mensch.Id.API.AccessControl;
using Mensch.Id.API.Models.Signing;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;

namespace Mensch.Id.API.Workflow.Signing;

public class SignatureTokenIssuer
{
    public const string Algorithm = SecurityAlgorithms.EcdsaSha512;
    public const string AlgorithmName = "ES512";
    private readonly IOptionsMonitor<OpenIddictServerOptions> serverOptions;
    private readonly SigningKeyProvider signingKeyProvider;

    public SignatureTokenIssuer(
        IOptionsMonitor<OpenIddictServerOptions> serverOptions,
        SigningKeyProvider signingKeyProvider)
    {
        this.serverOptions = serverOptions;
        this.signingKeyProvider = signingKeyProvider;
    }

    public string GetIssuer()
    {
        return serverOptions.CurrentValue.Issuer!.AbsoluteUri;
    }

    public string Issue(
        SignatureRequest request,
        SigningKey signingKey,
        DateTime signedTimestamp)
    {
        using var privateKey = signingKeyProvider.LoadPrivateKey(signingKey);
        var securityKey = new ECDsaSecurityKey(privateKey)
        {
            KeyId = signingKey.Id.ToString(),
            CryptoProviderFactory = new CryptoProviderFactory
            {
                CacheSignatureProviders = false
            }
        };
        var claims = BuildClaims(request);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = GetIssuer(),
            IssuedAt = signedTimestamp,
            Claims = claims,
            SigningCredentials = new SigningCredentials(securityKey, Algorithm)
        };
        var tokenHandler = new JsonWebTokenHandler
        {
            SetDefaultTimesOnTokenCreation = false
        };
        return tokenHandler.CreateToken(descriptor);
    }

    private static Dictionary<string, object> BuildClaims(SignatureRequest request)
    {
        var claims = new Dictionary<string, object>
        {
            [MenschIdClaimTypes.Subject] = request.MenschId,
            [JwtRegisteredClaimNames.Jti] = request.Id.ToString(),
            [SignatureTokenClaims.ChallengeId] = request.Id.ToString(),
            [SignatureTokenClaims.Sha512] = request.Sha512,
            [SignatureTokenClaims.Description] = request.Description
        };
        if (!string.IsNullOrEmpty(request.SubmitterName))
            claims[SignatureTokenClaims.SubmitterName] = request.SubmitterName;
        if (!string.IsNullOrEmpty(request.Filename))
            claims[SignatureTokenClaims.Filename] = request.Filename;
        if (!string.IsNullOrEmpty(request.MimeType))
            claims[SignatureTokenClaims.MimeType] = request.MimeType;
        return claims;
    }
}
