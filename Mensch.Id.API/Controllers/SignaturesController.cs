using System.Threading.Tasks;
using Mensch.Id.API.Setups;
using Mensch.Id.API.Workflow.Signing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net;

namespace Mensch.Id.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/signatures")]
public class SignaturesController : ControllerBase
{
    private readonly SignatureVerifier signatureVerifier;

    public SignaturesController(SignatureVerifier signatureVerifier)
    {
        this.signatureVerifier = signatureVerifier;
    }

    [HttpPost("verify")]
    [EnableRateLimiting(RateLimitingSetup.SignatureUploadPolicy)]
    [RequestSizeLimit(SignatureRequestFactory.MaxRequestBodySize)]
    [RequestFormLimits(MultipartBodyLengthLimit = SignatureRequestFactory.MaxRequestBodySize)]
    public async Task<IActionResult> Verify(
        [FromForm] string signature,
        IFormFile file)
    {
        if (string.IsNullOrWhiteSpace(signature))
            return BadRequest("Signature is missing");
        if (file == null)
            return BadRequest("No data was provided");
        if (file.Length > SignatureRequestFactory.MaxDataSize)
            return StatusCode((int)HttpStatusCode.RequestEntityTooLarge, $"Data must not be larger than {SignatureRequestFactory.MaxDataSize} bytes");
        await using var stream = file.OpenReadStream();
        var result = await signatureVerifier.Verify(stream, signature);
        return Ok(result);
    }
}
