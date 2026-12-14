using System;
using System.Linq;
using System.Threading.Tasks;
using Mensch.Id.API.Models;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Storage;
using Mensch.Id.API.Workflow.Signing;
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

    [HttpGet("/api/persons/{menschId}/[controller]")]
    public async Task<IActionResult> GetKeysOfPerson([FromRoute] MenschId menschId)
    {
        var signingKeys = await signingKeyStore
            .SearchAsync(
                x => x.PersonId == menschId.Value,
                orderBy: x => x.ValidSinceUtc,
                orderDirection: OrderDirection.Descending)
            .ToListAsync();
        var viewModels = signingKeys
            .Select(PublicSigningKeyViewModelBuilder.Build)
            .ToList();
        return Ok(viewModels);
    }

    [HttpGet("/api/persons/{menschId}/[controller]/current")]
    public async Task<IActionResult> GetCurrentKeyOfPerson([FromRoute] MenschId menschId)
    {
        var activeKey = await signingKeyStore.FirstOrDefaultAsync(x => x.PersonId == menschId.Value && x.Status == SigningKeyStatus.Active);
        if (activeKey == null || !SigningKeyProvider.IsValidAt(activeKey, DateTime.UtcNow))
            return NotFound();
        var viewModel = PublicSigningKeyViewModelBuilder.Build(activeKey);
        return Ok(viewModel);
    }
}
