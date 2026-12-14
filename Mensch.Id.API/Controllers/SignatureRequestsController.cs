using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Mensch.Id.API.AccessControl;
using Mensch.Id.API.AccessControl.Policies;
using Mensch.Id.API.Helpers;
using Mensch.Id.API.Models;
using Mensch.Id.API.Models.AccessControl;
using Mensch.Id.API.Models.ExternalServices;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Setups;
using Mensch.Id.API.Storage;
using Mensch.Id.API.ViewModels;
using Mensch.Id.API.Workflow.Email;
using Mensch.Id.API.Workflow.Signing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Mensch.Id.API.Controllers;

[ApiController]
[Route("api/signatureRequests")]
public class SignatureRequestsController : ControllerBase
{
    public const int MaxPendingRequestsPerPerson = 10;
    private const string ProfileIncompleteMessage = "You cannot answer signature requests yet because you haven't finished your profile yet";
    private const string DefaultDownloadFilename = "signature-request-data";
    private readonly ISignatureRequestStore requestStore;
    private readonly IReadonlyStore<Person> personStore;
    private readonly IFilesStore filesStore;
    private readonly IAccountStore accountStore;
    private readonly SigningKeyProvider signingKeyProvider;
    private readonly SignatureTokenIssuer tokenIssuer;
    private readonly IOptions<EmailSettings> emailSettings;
    private readonly IHttpContextAccessor httpContextAccessor;

    public SignatureRequestsController(
        ISignatureRequestStore requestStore,
        IReadonlyStore<Person> personStore,
        IFilesStore filesStore,
        IAccountStore accountStore,
        SigningKeyProvider signingKeyProvider,
        SignatureTokenIssuer tokenIssuer,
        IOptions<EmailSettings> emailSettings,
        IHttpContextAccessor httpContextAccessor)
    {
        this.requestStore = requestStore;
        this.personStore = personStore;
        this.filesStore = filesStore;
        this.accountStore = accountStore;
        this.signingKeyProvider = signingKeyProvider;
        this.tokenIssuer = tokenIssuer;
        this.emailSettings = emailSettings;
        this.httpContextAccessor = httpContextAccessor;
    }

    [AllowAnonymous]
    [HttpPost]
    [EnableRateLimiting(RateLimitingSetup.SignatureUploadPolicy)]
    [RequestSizeLimit(SignatureRequestFactory.MaxRequestBodySize)]
    [RequestFormLimits(MultipartBodyLengthLimit = SignatureRequestFactory.MaxRequestBodySize)]
    public async Task<IActionResult> CreateRequest(
        [FromForm] string menschId,
        [FromForm] string submitterName,
        [FromForm] string description,
        [FromForm] string filename,
        [FromForm] string mimeType,
        IFormFile file)
    {
        if (!MenschId.IsValid(menschId))
            return BadRequest("Invalid mensch.ID");
        var inputError = ValidateCreationInput(
            submitterName,
            description,
            filename,
            mimeType,
            file);
        if (inputError != null)
            return inputError;
        var normalizedMenschId = MenschId.Parse(menschId).Value;
        var now = DateTime.UtcNow;
        var pendingRequestCount = await CountPendingRequests(normalizedMenschId, now);
        if (pendingRequestCount >= MaxPendingRequestsPerPerson)
            return StatusCode((int)HttpStatusCode.TooManyRequests, "Too many pending signature requests for this mensch.ID");
        var personExists = await personStore.ExistsAsync(normalizedMenschId);
        string sha512 = null;
        if (personExists)
        {
            await using var hashingStream = file.OpenReadStream();
            sha512 = await HashingHelpers.ComputeSha512Hex(hashingStream);
        }
        var request = SignatureRequestFactory.Create(
            normalizedMenschId,
            submitterName,
            description,
            filename,
            mimeType,
            sha512,
            file.Length,
            personExists,
            now);
        if (personExists)
        {
            var dataId = SignatureRequestFactory.GetDataId(request.Id);
            await using var storingStream = file.OpenReadStream();
            await filesStore.StoreAsync(dataId, storingStream);
        }
        await requestStore.StoreAsync(request);
        var response = new SignatureRequestCreationResponse
        {
            ChallengeId = request.Id,
            ExpiresAt = request.ExpiresAt,
            AppLink = SignatureRequestFactory.BuildAppLink(request.Id),
            RequestLink = SignatureRequestFactory.BuildRequestLink(emailSettings.Value.WebsiteBaseUrl, request.Id)
        };
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpGet("{requestId:guid}/result")]
    public async Task<IActionResult> GetResult([FromRoute] Guid requestId)
    {
        var request = await requestStore.GetByIdAsync(requestId);
        if (request == null)
            return NotFound();
        var now = DateTime.UtcNow;
        var result = BuildResult(request, now);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{requestId:guid}/signature")]
    public async Task<IActionResult> DownloadSignature([FromRoute] Guid requestId)
    {
        var request = await requestStore.GetByIdAsync(requestId);
        if (request == null || request.State != SignatureRequestState.Signed || request.SignatureToken == null)
            return NotFound();
        var tokenBytes = Encoding.UTF8.GetBytes(request.SignatureToken);
        return File(tokenBytes, "application/jwt", $"signature-{request.Id}.jwt");
    }

    [Authorize(Policy = RegularUserPolicy.PolicyName)]
    [HttpGet]
    public async Task<IActionResult> GetMyPendingRequests()
    {
        var menschId = await GetMenschIdOfCurrentUser();
        if (menschId == null)
            return StatusCode((int)HttpStatusCode.ServiceUnavailable, ProfileIncompleteMessage);
        var now = DateTime.UtcNow;
        var requests = await requestStore
            .SearchAsync(
                x => x.MenschId == menschId
                     && x.State == SignatureRequestState.Pending
                     && x.ExpiresAt > now,
                orderBy: x => x.CreatedTimestamp,
                orderDirection: OrderDirection.Descending)
            .ToListAsync();
        var viewModels = requests
            .Select(BuildViewModel)
            .ToList();
        return Ok(viewModels);
    }

    [Authorize(Policy = RegularUserPolicy.PolicyName)]
    [HttpGet("{requestId:guid}")]
    public async Task<IActionResult> GetRequest([FromRoute] Guid requestId)
    {
        var menschId = await GetMenschIdOfCurrentUser();
        if (menschId == null)
            return StatusCode((int)HttpStatusCode.ServiceUnavailable, ProfileIncompleteMessage);
        var request = await requestStore.GetByIdAsync(requestId);
        if (request == null || request.MenschId != menschId)
            return NotFound();
        var viewModel = BuildViewModel(request);
        return Ok(viewModel);
    }

    [Authorize(Policy = RegularUserPolicy.PolicyName)]
    [HttpGet("{requestId:guid}/data")]
    public async Task<IActionResult> GetData(
        [FromRoute] Guid requestId,
        [FromQuery] bool download = false)
    {
        var menschId = await GetMenschIdOfCurrentUser();
        if (menschId == null)
            return StatusCode((int)HttpStatusCode.ServiceUnavailable, ProfileIncompleteMessage);
        var request = await requestStore.GetByIdAsync(requestId);
        if (request == null || request.MenschId != menschId)
            return NotFound();
        var now = DateTime.UtcNow;
        if (!request.IsDataStored || request.State != SignatureRequestState.Pending || request.ExpiresAt <= now)
            return StatusCode((int)HttpStatusCode.Gone, "The data is no longer available");
        var dataId = SignatureRequestFactory.GetDataId(request.Id);
        var stream = filesStore.GetById(dataId);
        Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        Response.Headers[HeaderNames.ContentSecurityPolicy] = "sandbox";
        var viewableContentType = ViewableContentTypeResolver.Resolve(request.MimeType, request.Filename);
        if (download || viewableContentType == null)
            return File(stream, "application/octet-stream", request.Filename ?? DefaultDownloadFilename);
        var contentDisposition = new ContentDispositionHeaderValue("inline");
        contentDisposition.SetHttpFileName(request.Filename ?? DefaultDownloadFilename);
        Response.Headers[HeaderNames.ContentDisposition] = contentDisposition.ToString();
        return File(stream, viewableContentType);
    }

    [Authorize(Policy = RegularUserPolicy.PolicyName)]
    [HttpPost("{requestId:guid}/sign")]
    public async Task<IActionResult> Sign([FromRoute] Guid requestId)
    {
        var isWebSession = AccessControlSetup.SelectScheme(HttpContext) == MenschIdAuthenticationSchemes.Session;
        if (isWebSession && !await RecentAuthentication.IsSessionRecentlyAuthenticated(HttpContext))
            return StatusCode((int)HttpStatusCode.Forbidden, RecentAuthentication.ReauthenticationRequiredMessage);
        return await Answer(requestId, SignatureRequestState.Signed);
    }

    [Authorize(Policy = RegularUserPolicy.PolicyName)]
    [HttpPost("{requestId:guid}/reject")]
    public Task<IActionResult> Reject([FromRoute] Guid requestId)
    {
        return Answer(requestId, SignatureRequestState.Rejected);
    }

    private async Task<IActionResult> Answer(
        Guid requestId,
        SignatureRequestState answer)
    {
        var menschId = await GetMenschIdOfCurrentUser();
        if (menschId == null)
            return StatusCode((int)HttpStatusCode.ServiceUnavailable, ProfileIncompleteMessage);
        var request = await requestStore.GetByIdAsync(requestId);
        if (request == null || request.MenschId != menschId)
            return NotFound();
        if (request.State != SignatureRequestState.Pending)
            return StatusCode((int)HttpStatusCode.Conflict, "Signature request has already been answered");
        var now = DateTime.UtcNow;
        if (request.ExpiresAt <= now)
            return StatusCode((int)HttpStatusCode.Gone, "Signature request has expired");
        Guid? signingKeyId = null;
        string signatureToken = null;
        if (answer == SignatureRequestState.Signed)
        {
            var signingKey = await signingKeyProvider.GetOrCreateActive(menschId, now);
            signingKeyId = signingKey.Id;
            signatureToken = tokenIssuer.Issue(
                request,
                signingKey,
                now);
        }
        var isAnswerStored = await requestStore.TryAnswer(
            request.Id,
            menschId,
            answer,
            now,
            signingKeyId,
            signatureToken);
        if (!isAnswerStored)
            return StatusCode((int)HttpStatusCode.Conflict, "Signature request has already been answered or has expired");
        var dataId = SignatureRequestFactory.GetDataId(request.Id);
        filesStore.Delete(dataId);
        return Ok();
    }

    private IActionResult ValidateCreationInput(
        string submitterName,
        string description,
        string filename,
        string mimeType,
        IFormFile file)
    {
        if (string.IsNullOrWhiteSpace(description))
            return BadRequest("Description is missing");
        if (description.Length > SignatureRequestFactory.MaxDescriptionLength)
            return BadRequest($"Description must not be longer than {SignatureRequestFactory.MaxDescriptionLength} characters");
        if (submitterName?.Length > SignatureRequestFactory.MaxSubmitterNameLength)
            return BadRequest($"Name must not be longer than {SignatureRequestFactory.MaxSubmitterNameLength} characters");
        if (filename?.Length > SignatureRequestFactory.MaxFilenameLength)
            return BadRequest($"Filename must not be longer than {SignatureRequestFactory.MaxFilenameLength} characters");
        if (mimeType?.Length > SignatureRequestFactory.MaxMimeTypeLength)
            return BadRequest($"MIME type must not be longer than {SignatureRequestFactory.MaxMimeTypeLength} characters");
        if (file == null || file.Length == 0)
            return BadRequest("No data to be signed was provided");
        if (file.Length > SignatureRequestFactory.MaxDataSize)
            return StatusCode((int)HttpStatusCode.RequestEntityTooLarge, $"Data must not be larger than {SignatureRequestFactory.MaxDataSize} bytes");
        return null;
    }

    private async Task<string> GetMenschIdOfCurrentUser()
    {
        var claims = ControllerHelpers.GetClaims(httpContextAccessor);
        var account = await accountStore.GetFromClaimsAsync(claims) as PersonAccount;
        return account?.PersonId;
    }

    private async Task<int> CountPendingRequests(
        string menschId,
        DateTime now)
    {
        var pendingRequests = await requestStore
            .SearchAsync(
                x => x.MenschId == menschId
                     && x.State == SignatureRequestState.Pending
                     && x.ExpiresAt > now)
            .ToListAsync();
        return pendingRequests.Count;
    }

    private static SignatureRequestResult BuildResult(
        SignatureRequest request,
        DateTime now)
    {
        var status = GetResultStatus(request, now);
        return new SignatureRequestResult
        {
            ChallengeId = request.Id,
            Status = status,
            State = request.State,
            ExpiresAt = request.ExpiresAt,
            SignatureToken = request.State == SignatureRequestState.Signed ? request.SignatureToken : null
        };
    }

    private static ServiceChallengeResultStatus GetResultStatus(
        SignatureRequest request,
        DateTime now)
    {
        if (request.State != SignatureRequestState.Pending)
            return ServiceChallengeResultStatus.Answered;
        if (request.ExpiresAt <= now)
            return ServiceChallengeResultStatus.Expired;
        return ServiceChallengeResultStatus.Pending;
    }

    private static SignatureRequestViewModel BuildViewModel(SignatureRequest request)
    {
        var viewableContentType = ViewableContentTypeResolver.Resolve(request.MimeType, request.Filename);
        return new SignatureRequestViewModel
        {
            Id = request.Id,
            SubmitterName = request.SubmitterName,
            Description = request.Description,
            Filename = request.Filename,
            MimeType = request.MimeType,
            Sha512 = request.Sha512,
            DataSize = request.DataSize,
            State = request.State,
            CreatedTimestamp = request.CreatedTimestamp,
            ExpiresAt = request.ExpiresAt,
            IsViewable = viewableContentType != null
        };
    }
}
