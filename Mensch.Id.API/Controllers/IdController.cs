using System;
using System.Linq;
using System.Threading.Tasks;
using Mensch.Id.API.Helpers;
using Mensch.Id.API.Models;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Storage;
using Mensch.Id.API.Workflow;
using Mensch.Id.API.Workflow.ViewModelBuilders;
using Microsoft.AspNetCore.Mvc;

namespace Mensch.Id.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class IdController : ControllerBase
    {
        private readonly ChallengeCreator challengeCreator;
        private readonly IStore<MenschIdChallenge> challengeStore;
        private readonly IReadonlyStore<Person> personStore;
        private readonly IReadonlyStore<SigningKey, Guid> signingKeyStore;

        public IdController(
            ChallengeCreator challengeCreator,
            IStore<MenschIdChallenge> challengeStore,
            IReadonlyStore<Person> personStore,
            IReadonlyStore<SigningKey, Guid> signingKeyStore)
        {
            this.challengeCreator = challengeCreator;
            this.challengeStore = challengeStore;
            this.personStore = personStore;
            this.signingKeyStore = signingKeyStore;
        }

        [HttpGet("random")]
        public IActionResult GetRandomId([FromQuery] DateOnly birthdate)
        {
            var idGenerator = new MenschIdGenerator();
            var id = idGenerator.Generate(birthdate);
            return Ok(id);
        }


        private const int MaxChallengeLength = 64;
        [HttpPost("{menschId}/challenge")]
        public async Task<IActionResult> CreateChallenge(
            [FromRoute] MenschId menschId,
            [FromQuery] int challengeLength = 6)
        {
            if (challengeLength < 1)
                return BadRequest("Challenge length must be 1 or greater");
            if (challengeLength > MaxChallengeLength)
                return BadRequest($"Challenge length cannot be greater than {MaxChallengeLength}");
            var challenge = await challengeCreator.Create(menschId.Value, challengeLength);
            if (!await personStore.ExistsAsync(menschId.Value))
                return Ok(challenge); // Return challenge, even if it isn't stored, to not give away which IDs are in use.
            await challengeStore.StoreAsync(challenge);
            return Ok(challenge);
        }

        [HttpGet("{menschId}/signingKeys")]
        public async Task<IActionResult> GetSigningKeys([FromRoute] MenschId menschId)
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

    }
}
