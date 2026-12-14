using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Mensch.Id.API.Workflow.Signing;

public class SigningKeySettings
{
    public const string AppSettingsSectionName = "Signing";

    public string PrivateKeyEncryptionKey { get; set; }
}

public class EncryptedPrivateKey
{
    public required byte[] Ciphertext { get; init; }
    public required byte[] Nonce { get; init; }
    public required byte[] Tag { get; init; }
}

public class SigningKeyEncryptor
{
    public const int EncryptionKeyLength = 32;
    public const string KeyGenerationCommand = "openssl rand -base64 32";
    private readonly IOptions<SigningKeySettings> settings;

    public SigningKeyEncryptor(IOptions<SigningKeySettings> settings)
    {
        this.settings = settings;
    }

    public EncryptedPrivateKey Encrypt(
        byte[] privateKey,
        Guid keyId,
        string personId)
    {
        var encryptionKey = GetEncryptionKey();
        var associatedData = BuildAssociatedData(keyId, personId);
        var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
        var ciphertext = new byte[privateKey.Length];
        var tag = new byte[AesGcm.TagByteSizes.MaxSize];
        using var aesGcm = new AesGcm(encryptionKey, tag.Length);
        aesGcm.Encrypt(
            nonce,
            privateKey,
            ciphertext,
            tag,
            associatedData);
        return new EncryptedPrivateKey
        {
            Ciphertext = ciphertext,
            Nonce = nonce,
            Tag = tag
        };
    }

    public byte[] Decrypt(
        EncryptedPrivateKey encryptedPrivateKey,
        Guid keyId,
        string personId)
    {
        var encryptionKey = GetEncryptionKey();
        var associatedData = BuildAssociatedData(keyId, personId);
        var privateKey = new byte[encryptedPrivateKey.Ciphertext.Length];
        using var aesGcm = new AesGcm(encryptionKey, encryptedPrivateKey.Tag.Length);
        aesGcm.Decrypt(
            encryptedPrivateKey.Nonce,
            encryptedPrivateKey.Ciphertext,
            encryptedPrivateKey.Tag,
            privateKey,
            associatedData);
        return privateKey;
    }

    public static bool IsValidEncryptionKey(string encodedKey)
    {
        if (string.IsNullOrWhiteSpace(encodedKey))
            return false;
        var buffer = new byte[EncryptionKeyLength + 1];
        var isDecoded = Convert.TryFromBase64String(encodedKey.Trim(), buffer, out var bytesWritten);
        return isDecoded && bytesWritten == EncryptionKeyLength;
    }

    public static string BuildInvalidKeyMessage()
    {
        return $"{SigningKeySettings.AppSettingsSectionName}:{nameof(SigningKeySettings.PrivateKeyEncryptionKey)} must be a base64-encoded "
               + $"{EncryptionKeyLength}-byte key. Generate one with '{KeyGenerationCommand}'.";
    }

    private byte[] GetEncryptionKey()
    {
        var encodedKey = settings.Value.PrivateKeyEncryptionKey;
        if (!IsValidEncryptionKey(encodedKey))
            throw new InvalidOperationException(BuildInvalidKeyMessage());
        return Convert.FromBase64String(encodedKey.Trim());
    }

    private static byte[] BuildAssociatedData(
        Guid keyId,
        string personId)
    {
        return Encoding.UTF8.GetBytes($"{keyId}:{personId}");
    }
}
