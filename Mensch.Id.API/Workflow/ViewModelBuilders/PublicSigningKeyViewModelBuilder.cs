using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.ViewModels;
using Mensch.Id.API.Workflow.Signing;

namespace Mensch.Id.API.Workflow.ViewModelBuilders;

public static class PublicSigningKeyViewModelBuilder
{
    public static PublicSigningKeyViewModel Build(SigningKey signingKey)
    {
        return new PublicSigningKeyViewModel
        {
            KeyId = signingKey.Id,
            PersonId = signingKey.PersonId,
            Status = signingKey.Status,
            ValidSinceUtc = signingKey.ValidSinceUtc,
            ValidUntilUtc = signingKey.ValidUntilUtc,
            Algorithm = SignatureTokenIssuer.AlgorithmName,
            PublicKeyPem = signingKey.PublicKeyPem
        };
    }
}
