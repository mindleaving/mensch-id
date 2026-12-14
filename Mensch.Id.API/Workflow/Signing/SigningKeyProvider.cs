using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Storage;
using MongoDB.Driver;

namespace Mensch.Id.API.Workflow.Signing;

public class SigningKeyProvider
{
    private readonly IStore<SigningKey, Guid> signingKeyStore;
    private readonly SigningKeyEncryptor encryptor;

    public SigningKeyProvider(
        IStore<SigningKey, Guid> signingKeyStore,
        SigningKeyEncryptor encryptor)
    {
        this.signingKeyStore = signingKeyStore;
        this.encryptor = encryptor;
    }

    public async Task<SigningKey> GetOrCreateActive(
        string personId,
        DateTime now)
    {
        var activeKey = await GetActive(personId);
        if (activeKey != null && IsValidAt(activeKey, now))
            return activeKey;
        if (activeKey != null)
        {
            activeKey.Status = SigningKeyStatus.Archived;
            await signingKeyStore.StoreAsync(activeKey);
        }
        var newKey = CreateKey(personId, now);
        try
        {
            await signingKeyStore.StoreAsync(newKey);
            return newKey;
        }
        catch (MongoWriteException exception) when (exception.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            var concurrentlyCreatedKey = await GetActive(personId);
            if (concurrentlyCreatedKey == null)
                throw;
            return concurrentlyCreatedKey;
        }
    }

    public ECDsa LoadPrivateKey(SigningKey signingKey)
    {
        var encryptedPrivateKey = new EncryptedPrivateKey
        {
            Ciphertext = signingKey.EncryptedPrivateKey,
            Nonce = signingKey.Nonce,
            Tag = signingKey.Tag
        };
        var privateKey = encryptor.Decrypt(
            encryptedPrivateKey,
            signingKey.Id,
            signingKey.PersonId);
        var ecdsa = ECDsa.Create();
        ecdsa.ImportECPrivateKey(privateKey, out _);
        CryptographicOperations.ZeroMemory(privateKey);
        return ecdsa;
    }

    public static bool IsValidAt(
        SigningKey signingKey,
        DateTime timestamp)
    {
        if (timestamp < signingKey.ValidSinceUtc)
            return false;
        return signingKey.ValidUntilUtc == null || timestamp < signingKey.ValidUntilUtc;
    }

    private static DateTime TruncateToSeconds(DateTime timestamp)
    {
        return new DateTime(timestamp.Ticks - timestamp.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
    }

    private Task<SigningKey> GetActive(string personId)
    {
        return signingKeyStore.FirstOrDefaultAsync(x => x.PersonId == personId && x.Status == SigningKeyStatus.Active);
    }

    private SigningKey CreateKey(
        string personId,
        DateTime now)
    {
        var keyId = Guid.NewGuid();
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP521);
        var privateKey = ecdsa.ExportECPrivateKey();
        var encryptedPrivateKey = encryptor.Encrypt(
            privateKey,
            keyId,
            personId);
        CryptographicOperations.ZeroMemory(privateKey);
        return new SigningKey
        {
            Id = keyId,
            PersonId = personId,
            Status = SigningKeyStatus.Active,
            ValidSinceUtc = TruncateToSeconds(now),
            PublicKeyPem = ecdsa.ExportSubjectPublicKeyInfoPem(),
            EncryptedPrivateKey = encryptedPrivateKey.Ciphertext,
            Nonce = encryptedPrivateKey.Nonce,
            Tag = encryptedPrivateKey.Tag
        };
    }
}
