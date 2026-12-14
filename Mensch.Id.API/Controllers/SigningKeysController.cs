using System;
using System.Threading.Tasks;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Storage;
using Mensch.Id.API.Workflow.ViewModelBuilders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mensch.Id.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/signingKeys")]
public class SigningKeysController : ControllerBase
{
    private readonly IReadonlyStore<SigningKey, Guid> signingKeyStore;

    public SigningKeysController(IReadonlyStore<SigningKey, Guid> signingKeyStore)
    {
        this.signingKeyStore = signingKeyStore;
    }

    [HttpGet("{keyId:guid}")]
    public async Task<IActionResult> GetKey([FromRoute] Guid keyId)
    {
        var signingKey = await signingKeyStore.GetByIdAsync(keyId);
        if (signingKey == null)
            return NotFound();
        var viewModel = PublicSigningKeyViewModelBuilder.Build(signingKey);
        return Ok(viewModel);
    }
}
