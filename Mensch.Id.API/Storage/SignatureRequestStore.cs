using System;
using System.Threading.Tasks;
using Mensch.Id.API.Models.Signing;
using MongoDB.Driver;

namespace Mensch.Id.API.Storage;

public class SignatureRequestStore : GenericStore<SignatureRequest, Guid>, ISignatureRequestStore
{
    public SignatureRequestStore(IMongoDatabase mongoDatabase)
        : base(mongoDatabase)
    {
    }

    public async Task<bool> TryAnswer(
        Guid requestId,
        string menschId,
        SignatureRequestState answer,
        DateTime answeredTimestamp,
        Guid? signingKeyId,
        string signatureToken)
    {
        var filter = Builders<SignatureRequest>.Filter.Where(
            x => x.Id == requestId
                 && x.MenschId == menschId
                 && x.State == SignatureRequestState.Pending
                 && x.ExpiresAt > answeredTimestamp);
        var update = Builders<SignatureRequest>.Update
            .Set(x => x.State, answer)
            .Set(x => x.AnsweredTimestamp, answeredTimestamp)
            .Set(x => x.SigningKeyId, signingKeyId)
            .Set(x => x.SignatureToken, signatureToken)
            .Set(x => x.IsDataStored, false);
        var result = await collection.UpdateOneAsync(filter, update);
        return result.ModifiedCount == 1;
    }

    public Task MarkDataAsDeleted(Guid requestId)
    {
        var filter = Builders<SignatureRequest>.Filter.Eq(x => x.Id, requestId);
        var update = Builders<SignatureRequest>.Update.Set(x => x.IsDataStored, false);
        return collection.UpdateOneAsync(filter, update);
    }
}
