using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Mensch.Id.API.Controllers;
using Mensch.Id.API.Models;
using Mensch.Id.API.Models.AccessControl;
using Mensch.Id.API.Models.ExternalServices;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Storage;
using Mensch.Id.API.Test.TestInfrastructure;
using Mensch.Id.API.ViewModels;
using Mensch.Id.API.Workflow.Signing;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using NUnit.Framework;

namespace Mensch.Id.API.Test.Integration;

[Category("IntegrationTest")]
public class SignatureRequestIntegrationTest
{
    private const string Password = "Password123!";
    private const string MenschId = "19900101-ACDEF";
    private const string OtherMenschId = "19991231-Z2345";
    private static readonly byte[] Data = Encoding.UTF8.GetBytes("Contract text to be signed");
    private MenschIdWebApplicationFactory factory;

    [SetUp]
    public void Setup()
    {
        factory = new MenschIdWebApplicationFactory();
    }

    [TearDown]
    public void TearDown()
    {
        factory.Dispose();
    }

    [Test]
    public async Task SignedRequestCanBeDownloadedAndVerified()
    {
        var ownerClient = await CreateLoggedInUserClient("owner@example.org", MenschId);
        var creationResponse = await CreateRequest(MenschId, Data, "Jane Doe", "contract.txt", "text/plain");

        var pendingRequests = await GetJson<SignatureRequestViewModel[]>(ownerClient, "api/signatureRequests");
        Assert.That(pendingRequests.Select(x => x.Id), Does.Contain(creationResponse.ChallengeId));
        var request = await GetJson<SignatureRequestViewModel>(ownerClient, $"api/signatureRequests/{creationResponse.ChallengeId}");
        Assert.That(request.Sha512, Is.EqualTo(Convert.ToHexStringLower(SHA512.HashData(Data))));
        Assert.That(request.IsViewable, Is.True);
        var dataResponse = await ownerClient.GetAsync($"api/signatureRequests/{creationResponse.ChallengeId}/data");
        Assert.That(dataResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await dataResponse.Content.ReadAsByteArrayAsync(), Is.EqualTo(Data));
        Assert.That(dataResponse.Content.Headers.ContentType!.MediaType, Is.EqualTo("text/plain"));
        Assert.That(dataResponse.Headers.GetValues("X-Content-Type-Options"), Does.Contain("nosniff"));

        var signResponse = await ownerClient.PostAsync($"api/signatureRequests/{creationResponse.ChallengeId}/sign", null);

        Assert.That(signResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(DataFileExists(creationResponse.ChallengeId), Is.False);
        var anonymousClient = CreateClient();
        var result = await GetJson<SignatureRequestResult>(anonymousClient, $"api/signatureRequests/{creationResponse.ChallengeId}/result");
        Assert.That(result.Status, Is.EqualTo(ServiceChallengeResultStatus.Answered));
        Assert.That(result.State, Is.EqualTo(SignatureRequestState.Signed));
        var downloadedSignature = await anonymousClient.GetStringAsync($"api/signatureRequests/{creationResponse.ChallengeId}/signature");
        Assert.That(downloadedSignature, Is.EqualTo(result.SignatureToken));
        var token = new JsonWebToken(result.SignatureToken);
        var signingKey = await GetJson<PublicSigningKeyViewModel>(anonymousClient, $"api/signingKeys/{token.Kid}");
        Assert.That(signingKey.PersonId, Is.EqualTo(MenschId));
        Assert.That(signingKey.Algorithm, Is.EqualTo("ES512"));
        var personKeys = await GetJson<PublicSigningKeyViewModel[]>(anonymousClient, $"api/persons/{MenschId}/signingKeys");
        Assert.That(personKeys.Select(x => x.KeyId), Is.EqualTo(new[] { signingKey.KeyId }));
        var currentKey = await GetJson<PublicSigningKeyViewModel>(anonymousClient, $"api/persons/{MenschId}/signingKeys/current");
        Assert.That(currentKey.KeyId, Is.EqualTo(signingKey.KeyId));
        var otherPersonKeyResponse = await anonymousClient.GetAsync($"api/persons/{OtherMenschId}/signingKeys/current");
        Assert.That(otherPersonKeyResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        var verificationResult = await Verify(Data, result.SignatureToken);
        Assert.That(verificationResult.Status, Is.EqualTo(SignatureVerificationStatus.Valid));
        Assert.That(verificationResult.MenschId, Is.EqualTo(MenschId));
        Assert.That(verificationResult.SubmitterName, Is.EqualTo("Jane Doe"));
        var modifiedData = Encoding.UTF8.GetBytes("Modified contract text");
        var mismatchResult = await Verify(modifiedData, result.SignatureToken);
        Assert.That(mismatchResult.Status, Is.EqualTo(SignatureVerificationStatus.HashMismatch));
    }

    [Test]
    public async Task SecondSignatureUsesSameKey()
    {
        var ownerClient = await CreateLoggedInUserClient("owner@example.org", MenschId);
        var firstRequest = await CreateRequest(MenschId, Data);
        var secondRequest = await CreateRequest(MenschId, Data);

        await ownerClient.PostAsync($"api/signatureRequests/{firstRequest.ChallengeId}/sign", null);
        await ownerClient.PostAsync($"api/signatureRequests/{secondRequest.ChallengeId}/sign", null);

        var anonymousClient = CreateClient();
        var firstResult = await GetJson<SignatureRequestResult>(anonymousClient, $"api/signatureRequests/{firstRequest.ChallengeId}/result");
        var secondResult = await GetJson<SignatureRequestResult>(anonymousClient, $"api/signatureRequests/{secondRequest.ChallengeId}/result");
        Assert.That(new JsonWebToken(secondResult.SignatureToken).Kid, Is.EqualTo(new JsonWebToken(firstResult.SignatureToken).Kid));
    }

    [Test]
    public async Task RejectedRequestDeletesDataAndHasNoSignature()
    {
        var ownerClient = await CreateLoggedInUserClient("owner@example.org", MenschId);
        var creationResponse = await CreateRequest(MenschId, Data);
        Assert.That(DataFileExists(creationResponse.ChallengeId), Is.True);

        var rejectResponse = await ownerClient.PostAsync($"api/signatureRequests/{creationResponse.ChallengeId}/reject", null);

        Assert.That(rejectResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(DataFileExists(creationResponse.ChallengeId), Is.False);
        var anonymousClient = CreateClient();
        var result = await GetJson<SignatureRequestResult>(anonymousClient, $"api/signatureRequests/{creationResponse.ChallengeId}/result");
        Assert.That(result.State, Is.EqualTo(SignatureRequestState.Rejected));
        Assert.That(result.SignatureToken, Is.Null);
        var signatureResponse = await anonymousClient.GetAsync($"api/signatureRequests/{creationResponse.ChallengeId}/signature");
        Assert.That(signatureResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var secondAnswerResponse = await ownerClient.PostAsync($"api/signatureRequests/{creationResponse.ChallengeId}/sign", null);
        Assert.That(secondAnswerResponse.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task OtherUserCannotAccessRequest()
    {
        await CreatePerson(MenschId);
        var otherClient = await CreateLoggedInUserClient("other@example.org", OtherMenschId);
        var creationResponse = await CreateRequest(MenschId, Data);

        var getResponse = await otherClient.GetAsync($"api/signatureRequests/{creationResponse.ChallengeId}");
        var dataResponse = await otherClient.GetAsync($"api/signatureRequests/{creationResponse.ChallengeId}/data");
        var signResponse = await otherClient.PostAsync($"api/signatureRequests/{creationResponse.ChallengeId}/sign", null);

        Assert.That(getResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(dataResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(signResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var pendingRequests = await GetJson<SignatureRequestViewModel[]>(otherClient, "api/signatureRequests");
        Assert.That(pendingRequests, Is.Empty);
    }

    [Test]
    public async Task TooLargeDataIsRejected()
    {
        await CreatePerson(MenschId);
        var tooLargeData = new byte[SignatureRequestFactory.MaxDataSize + 1];

        var response = await PostRequest(MenschId, tooLargeData);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.RequestEntityTooLarge));
    }

    [Test]
    public async Task PendingRequestsPerPersonAreLimited()
    {
        await CreatePerson(MenschId);
        for (var requestIndex = 0; requestIndex < SignatureRequestsController.MaxPendingRequestsPerPerson; requestIndex++)
        {
            await CreateRequest(MenschId, Data);
        }

        var response = await PostRequest(MenschId, Data);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
    }

    [Test]
    public async Task RequestForUnknownMenschIdLooksPendingButStoresNoData()
    {
        var creationResponse = await CreateRequest(OtherMenschId, Data);

        var anonymousClient = CreateClient();
        var result = await GetJson<SignatureRequestResult>(anonymousClient, $"api/signatureRequests/{creationResponse.ChallengeId}/result");
        Assert.That(result.Status, Is.EqualTo(ServiceChallengeResultStatus.Pending));
        Assert.That(DataFileExists(creationResponse.ChallengeId), Is.False);
        await using var scope = factory.Services.CreateAsyncScope();
        var requestStore = scope.ServiceProvider.GetRequiredService<ISignatureRequestStore>();
        var storedRequest = await requestStore.GetByIdAsync(creationResponse.ChallengeId);
        Assert.That(storedRequest.Sha512, Is.Null);
        Assert.That(storedRequest.IsDataStored, Is.False);
    }

    [Test]
    public async Task CleanupDeletesDataOfExpiredRequests()
    {
        await CreatePerson(MenschId);
        var creationResponse = await CreateRequest(MenschId, Data);
        var cleanupService = factory.Services.GetRequiredService<SignatureRequestDataCleanupService>();

        await cleanupService.RunCleanup(DateTime.UtcNow);
        Assert.That(DataFileExists(creationResponse.ChallengeId), Is.True);
        await cleanupService.RunCleanup(DateTime.UtcNow.Add(SignatureRequestFactory.Lifetime).AddMinutes(1));

        Assert.That(DataFileExists(creationResponse.ChallengeId), Is.False);
        await using var scope = factory.Services.CreateAsyncScope();
        var requestStore = scope.ServiceProvider.GetRequiredService<ISignatureRequestStore>();
        var storedRequest = await requestStore.GetByIdAsync(creationResponse.ChallengeId);
        Assert.That(storedRequest.IsDataStored, Is.False);
    }

    [Test]
    public async Task VerificationStoresNothing()
    {
        var fileCountBefore = CountDataFiles();

        var result = await Verify(Data, "not-a-token");

        Assert.That(result.Status, Is.EqualTo(SignatureVerificationStatus.InvalidToken));
        Assert.That(CountDataFiles(), Is.EqualTo(fileCountBefore));
        await using var scope = factory.Services.CreateAsyncScope();
        var requestStore = scope.ServiceProvider.GetRequiredService<ISignatureRequestStore>();
        var storedRequests = await requestStore.GetAllAsync().ToListAsync();
        Assert.That(storedRequests, Is.Empty);
    }

    private bool DataFileExists(Guid requestId)
    {
        var dataId = SignatureRequestFactory.GetDataId(requestId);
        return File.Exists(Path.Combine(factory.FileStoreDirectory, dataId));
    }

    private int CountDataFiles()
    {
        if (!Directory.Exists(factory.FileStoreDirectory))
            return 0;
        return Directory.GetFiles(factory.FileStoreDirectory).Length;
    }

    private HttpClient CreateClient()
    {
        var options = new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(MenschIdWebApplicationFactory.ApiBaseUrl),
            HandleCookies = true
        };
        return factory.CreateClient(options);
    }

    private async Task<SignatureRequestCreationResponse> CreateRequest(
        string menschId,
        byte[] data,
        string submitterName = null,
        string filename = null,
        string mimeType = null)
    {
        var response = await PostRequest(
            menschId,
            data,
            submitterName,
            filename,
            mimeType);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<SignatureRequestCreationResponse>(json, ApiJsonSerializerOptions.Default);
    }

    private async Task<HttpResponseMessage> PostRequest(
        string menschId,
        byte[] data,
        string submitterName = null,
        string filename = null,
        string mimeType = null)
    {
        var client = CreateClient();
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(menschId), "menschId");
        content.Add(new StringContent("Please sign the contract"), "description");
        if (submitterName != null)
            content.Add(new StringContent(submitterName), "submitterName");
        if (filename != null)
            content.Add(new StringContent(filename), "filename");
        if (mimeType != null)
            content.Add(new StringContent(mimeType), "mimeType");
        var fileContent = new ByteArrayContent(data);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(fileContent, "file", "data.bin");
        return await client.PostAsync("api/signatureRequests", content);
    }

    private async Task<SignatureVerificationResult> Verify(
        byte[] data,
        string signature)
    {
        var client = CreateClient();
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(signature), "signature");
        content.Add(new ByteArrayContent(data), "file", "data.bin");
        var response = await client.PostAsync("api/signatures/verify", content);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<SignatureVerificationResult>(json, ApiJsonSerializerOptions.Default);
    }

    private static async Task<T> GetJson<T>(
        HttpClient client,
        string path)
    {
        var response = await client.GetAsync(path);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), await response.Content.ReadAsStringAsync());
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(json, ApiJsonSerializerOptions.Default);
    }

    private async Task CreatePerson(string menschId)
    {
        if (await factory.PersonStore.ExistsAsync(menschId))
            return;
        var person = new Person(menschId, DateTime.UtcNow, Guid.NewGuid().ToString());
        await factory.PersonStore.StoreAsync(person);
    }

    private async Task<HttpClient> CreateLoggedInUserClient(
        string email,
        string personId)
    {
        await CreatePerson(personId);
        var account = new LocalAccount
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            IsEmailVerified = true,
            PersonId = personId
        };
        account.PasswordHash = new PasswordHasher<IAccountWithPassword>().HashPassword(account, Password);
        await factory.AccountStore.StoreAsync(account);
        var client = CreateClient();
        var loginInformation = new LoginInformation(email, Password);
        var loginContent = new StringContent(
            JsonSerializer.Serialize(loginInformation, ApiJsonSerializerOptions.Default),
            Encoding.UTF8,
            "application/json");
        var response = await client.PostAsync("api/accounts/login", loginContent);
        response.EnsureSuccessStatusCode();
        return client;
    }
}
