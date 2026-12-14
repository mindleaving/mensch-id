using System;
using System.Linq;
using System.Threading.Tasks;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Test.TestInfrastructure;
using NUnit.Framework;

namespace Mensch.Id.API.Test.Workflow.Signing;

public class SigningKeyProviderTest
{
    private const string PersonId = "19900101-ACDEF";

    [Test]
    public async Task ActiveKeyIsReused()
    {
        var store = new InMemoryStore<SigningKey, Guid>();
        var provider = SigningTestHelpers.CreateProvider(store);
        var now = DateTime.UtcNow;

        var firstKey = await provider.GetOrCreateActive(PersonId, now);
        var secondKey = await provider.GetOrCreateActive(PersonId, now.AddMinutes(1));

        Assert.That(secondKey.Id, Is.EqualTo(firstKey.Id));
        Assert.That(store.Items, Has.Count.EqualTo(1));
        Assert.That(firstKey.Status, Is.EqualTo(SigningKeyStatus.Active));
    }

    [Test]
    public async Task ExpiredActiveKeyIsArchivedAndReplaced()
    {
        var store = new InMemoryStore<SigningKey, Guid>();
        var provider = SigningTestHelpers.CreateProvider(store);
        var now = DateTime.UtcNow;
        var firstKey = await provider.GetOrCreateActive(PersonId, now);
        firstKey.ValidUntilUtc = now.AddDays(1);
        await store.StoreAsync(firstKey);

        var secondKey = await provider.GetOrCreateActive(PersonId, now.AddDays(2));

        Assert.That(secondKey.Id, Is.Not.EqualTo(firstKey.Id));
        var storedFirstKey = store.Items.Single(x => x.Id == firstKey.Id);
        Assert.That(storedFirstKey.Status, Is.EqualTo(SigningKeyStatus.Archived));
        Assert.That(secondKey.Status, Is.EqualTo(SigningKeyStatus.Active));
    }

    [Test]
    public async Task PrivateKeyIsP521AndMatchesPublicKey()
    {
        var store = new InMemoryStore<SigningKey, Guid>();
        var provider = SigningTestHelpers.CreateProvider(store);
        var signingKey = await provider.GetOrCreateActive(PersonId, DateTime.UtcNow);

        using var privateKey = provider.LoadPrivateKey(signingKey);

        Assert.That(privateKey.KeySize, Is.EqualTo(521));
        Assert.That(privateKey.ExportSubjectPublicKeyInfoPem(), Is.EqualTo(signingKey.PublicKeyPem));
    }
}
