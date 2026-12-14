using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Mensch.Id.API.Helpers;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Test.TestInfrastructure;
using Mensch.Id.API.Workflow.Signing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;

namespace Mensch.Id.API.Test.Workflow.Signing;

public class SignatureVerifierTest
{
    private const string PersonId = "19900101-ACDEF";
    private static readonly byte[] Data = Encoding.UTF8.GetBytes("Data to be signed");
    private InMemoryStore<SigningKey, Guid> signingKeyStore;
    private SigningKeyProvider signingKeyProvider;
    private SignatureTokenIssuer tokenIssuer;
    private SignatureVerifier verifier;

    [SetUp]
    public void Setup()
    {
        signingKeyStore = new InMemoryStore<SigningKey, Guid>();
        signingKeyProvider = SigningTestHelpers.CreateProvider(signingKeyStore);
        tokenIssuer = SigningTestHelpers.CreateIssuer(signingKeyProvider);
        verifier = new SignatureVerifier(signingKeyStore, tokenIssuer);
    }

    [Test]
    public async Task TokenContainsExpectedHeaderAndClaims()
    {
        var token = await IssueToken("Jane Doe", "contract.pdf", "application/pdf");

        var jsonWebToken = new JsonWebToken(token);
        var signingKey = signingKeyStore.Items.Single();
        Assert.That(jsonWebToken.Alg, Is.EqualTo("ES512"));
        Assert.That(jsonWebToken.Kid, Is.EqualTo(signingKey.Id.ToString()));
        Assert.That(jsonWebToken.Subject, Is.EqualTo(PersonId));
        Assert.That(jsonWebToken.Issuer, Is.EqualTo(SigningTestHelpers.Issuer));
        Assert.That(jsonWebToken.GetPayloadValue<string>(SignatureTokenClaims.SubmitterName), Is.EqualTo("Jane Doe"));
        Assert.That(jsonWebToken.GetPayloadValue<string>(SignatureTokenClaims.Filename), Is.EqualTo("contract.pdf"));
        Assert.That(jsonWebToken.GetPayloadValue<string>(SignatureTokenClaims.MimeType), Is.EqualTo("application/pdf"));
        Assert.That(jsonWebToken.TryGetPayloadValue<long>(JwtRegisteredClaimNames.Exp, out _), Is.False);
    }

    [Test]
    public async Task OptionalClaimsAreOmittedWhenNotProvided()
    {
        var token = await IssueToken(null, null, null);

        var jsonWebToken = new JsonWebToken(token);
        Assert.That(jsonWebToken.TryGetPayloadValue<string>(SignatureTokenClaims.SubmitterName, out _), Is.False);
        Assert.That(jsonWebToken.TryGetPayloadValue<string>(SignatureTokenClaims.Filename, out _), Is.False);
        Assert.That(jsonWebToken.TryGetPayloadValue<string>(SignatureTokenClaims.MimeType, out _), Is.False);
        Assert.That(jsonWebToken.GetPayloadValue<string>(SignatureTokenClaims.Description), Is.EqualTo("Please sign"));
    }

    [Test]
    public async Task OriginalDataAndTokenAreValid()
    {
        var token = await IssueToken("Jane Doe", "contract.pdf", "application/pdf");

        var result = await Verify(Data, token);

        Assert.That(result.Status, Is.EqualTo(SignatureVerificationStatus.Valid));
        Assert.That(result.MenschId, Is.EqualTo(PersonId));
        Assert.That(result.KeyStatus, Is.EqualTo(SigningKeyStatus.Active));
        Assert.That(result.SubmitterName, Is.EqualTo("Jane Doe"));
        Assert.That(result.Filename, Is.EqualTo("contract.pdf"));
    }

    [Test]
    public async Task ModifiedDataIsHashMismatch()
    {
        var token = await IssueToken(null, null, null);
        var modifiedData = Encoding.UTF8.GetBytes("Other data");

        var result = await Verify(modifiedData, token);

        Assert.That(result.Status, Is.EqualTo(SignatureVerificationStatus.HashMismatch));
    }

    [Test]
    public async Task TamperedTokenIsInvalidSignature()
    {
        var token = await IssueToken(null, null, null);
        var tokenParts = token.Split('.');
        var tamperedPayload = Base64UrlEncoder.Encode(
            Base64UrlEncoder.Decode(tokenParts[1]).Replace("Please sign", "Please SIGN"));
        var tamperedToken = $"{tokenParts[0]}.{tamperedPayload}.{tokenParts[2]}";

        var result = await Verify(Data, tamperedToken);

        Assert.That(result.Status, Is.EqualTo(SignatureVerificationStatus.InvalidSignature));
        Assert.That(result.MenschId, Is.Null);
    }

    [Test]
    public async Task UnknownKeyIsReported()
    {
        var token = await IssueToken(null, null, null);
        var signingKey = signingKeyStore.Items.Single();
        await signingKeyStore.DeleteAsync(signingKey.Id);

        var result = await Verify(Data, token);

        Assert.That(result.Status, Is.EqualTo(SignatureVerificationStatus.UnknownKey));
    }

    [Test]
    public async Task MalformedTokenIsInvalidToken()
    {
        var result = await Verify(Data, "not-a-token");

        Assert.That(result.Status, Is.EqualTo(SignatureVerificationStatus.InvalidToken));
        Assert.That(result.Sha512, Has.Length.EqualTo(128));
    }

    [Test]
    public async Task CompromisedKeyIsReportedWithValidSignature()
    {
        var token = await IssueToken(null, null, null);
        var signingKey = signingKeyStore.Items.Single();
        signingKey.Status = SigningKeyStatus.Compromised;
        await signingKeyStore.StoreAsync(signingKey);

        var result = await Verify(Data, token);

        Assert.That(result.Status, Is.EqualTo(SignatureVerificationStatus.Valid));
        Assert.That(result.KeyStatus, Is.EqualTo(SigningKeyStatus.Compromised));
    }

    [Test]
    public async Task SignatureAfterKeyValidityIsReported()
    {
        var token = await IssueToken(null, null, null);
        var signingKey = signingKeyStore.Items.Single();
        signingKey.ValidUntilUtc = signingKey.ValidSinceUtc;
        await signingKeyStore.StoreAsync(signingKey);

        var result = await Verify(Data, token);

        Assert.That(result.Status, Is.EqualTo(SignatureVerificationStatus.OutsideKeyValidity));
    }

    private async Task<string> IssueToken(
        string submitterName,
        string filename,
        string mimeType)
    {
        await using var dataStream = new MemoryStream(Data);
        var sha512 = await HashingHelpers.ComputeSha512Hex(dataStream);
        var now = DateTime.UtcNow;
        var request = SignatureRequestFactory.Create(
            PersonId,
            submitterName,
            "Please sign",
            filename,
            mimeType,
            sha512,
            Data.Length,
            true,
            now);
        var signingKey = await signingKeyProvider.GetOrCreateActive(PersonId, now);
        return tokenIssuer.Issue(
            request,
            signingKey,
            now.AddSeconds(1));
    }

    private async Task<SignatureVerificationResult> Verify(
        byte[] data,
        string token)
    {
        await using var dataStream = new MemoryStream(data);
        return await verifier.Verify(dataStream, token);
    }
}
