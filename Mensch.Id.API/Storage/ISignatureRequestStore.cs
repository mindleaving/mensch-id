using System;
using System.Threading.Tasks;
using Mensch.Id.API.Models.Signing;

namespace Mensch.Id.API.Storage;

public interface ISignatureRequestStore : IStore<SignatureRequest, Guid>
{
    Task<bool> TryAnswer(
        Guid requestId,
        string menschId,
        SignatureRequestState answer,
        DateTime answeredTimestamp,
        Guid? signingKeyId,
        string signatureToken);

    Task MarkDataAsDeleted(Guid requestId);
}
