using System;
using System.Security.Cryptography;
using Mensch.Id.API.Test.TestInfrastructure;
using Mensch.Id.API.Workflow.Signing;
using NUnit.Framework;

namespace Mensch.Id.API.Test.Workflow.Signing;

public class SigningKeyEncryptorTest
{
    private const string PersonId = "19900101-ACDEF";

    [Test]
    public void EncryptedKeyCanBeDecrypted()
    {
        var encryptor = SigningTestHelpers.CreateEncryptor();
        var keyId = Guid.NewGuid();
        var privateKey = RandomNumberGenerator.GetBytes(100);

        var encryptedPrivateKey = encryptor.Encrypt(
            privateKey,
            keyId,
            PersonId);
        var decryptedPrivateKey = encryptor.Decrypt(
            encryptedPrivateKey,
            keyId,
            PersonId);

        Assert.That(encryptedPrivateKey.Ciphertext, Is.Not.EqualTo(privateKey));
        Assert.That(decryptedPrivateKey, Is.EqualTo(privateKey));
    }

    [Test]
    public void DecryptionForOtherPersonFails()
    {
        var encryptor = SigningTestHelpers.CreateEncryptor();
        var keyId = Guid.NewGuid();
        var privateKey = RandomNumberGenerator.GetBytes(100);
        var encryptedPrivateKey = encryptor.Encrypt(
            privateKey,
            keyId,
            PersonId);

        Assert.That(
            () => encryptor.Decrypt(encryptedPrivateKey, keyId, "19900101-BCDEF"),
            Throws.InstanceOf<CryptographicException>());
        Assert.That(
            () => encryptor.Decrypt(encryptedPrivateKey, Guid.NewGuid(), PersonId),
            Throws.InstanceOf<CryptographicException>());
    }

    [Test]
    public void DecryptionWithOtherEncryptionKeyFails()
    {
        var encryptor = SigningTestHelpers.CreateEncryptor();
        var otherEncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var otherEncryptor = SigningTestHelpers.CreateEncryptor(otherEncryptionKey);
        var keyId = Guid.NewGuid();
        var encryptedPrivateKey = encryptor.Encrypt(
            RandomNumberGenerator.GetBytes(100),
            keyId,
            PersonId);

        Assert.That(
            () => otherEncryptor.Decrypt(encryptedPrivateKey, keyId, PersonId),
            Throws.InstanceOf<CryptographicException>());
    }

    [Test]
    [TestCase(SigningTestHelpers.EncryptionKeyBase64, true)]
    [TestCase(" " + SigningTestHelpers.EncryptionKeyBase64 + " ", true)]
    [TestCase("", false)]
    [TestCase(null, false)]
    [TestCase("c2hvcnQ=", false)]
    [TestCase("not base64!", false)]
    [TestCase("Zm9yLXRlc3RzLW9ubHktMzItYnl0ZXMtbG9uZy1rZXktdG9vLWxvbmc=", false)]
    public void EncryptionKeyIsValidatedForFormatAndLength(
        string encryptionKey,
        bool expected)
    {
        var actual = SigningKeyEncryptor.IsValidEncryptionKey(encryptionKey);

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    [TestCase("")]
    [TestCase("c2hvcnQ=")]
    public void MissingOrInvalidEncryptionKeyThrows(string encryptionKey)
    {
        var encryptor = SigningTestHelpers.CreateEncryptor(encryptionKey);

        Assert.That(
            () => encryptor.Encrypt(new byte[10], Guid.NewGuid(), PersonId),
            Throws.InstanceOf<InvalidOperationException>());
    }
}
