using System;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Workflow.Signing;
using Microsoft.Extensions.Options;
using Moq;
using OpenIddict.Server;

namespace Mensch.Id.API.Test.TestInfrastructure;

public static class SigningTestHelpers
{
    public const string EncryptionKeyBase64 = "Zm9yLXRlc3RzLW9ubHktMzItYnl0ZXMtbG9uZy1rZXk=";
    public const string Issuer = "https://mensch.id/";

    public static SigningKeyEncryptor CreateEncryptor(string encryptionKey = EncryptionKeyBase64)
    {
        var settings = new SigningKeySettings
        {
            PrivateKeyEncryptionKey = encryptionKey
        };
        return new SigningKeyEncryptor(Options.Create(settings));
    }

    public static SigningKeyProvider CreateProvider(InMemoryStore<SigningKey, Guid> signingKeyStore)
    {
        var encryptor = CreateEncryptor();
        return new SigningKeyProvider(signingKeyStore, encryptor);
    }

    public static SignatureTokenIssuer CreateIssuer(SigningKeyProvider signingKeyProvider)
    {
        var serverOptions = new OpenIddictServerOptions
        {
            Issuer = new Uri(Issuer)
        };
        var serverOptionsMonitor = Mock.Of<IOptionsMonitor<OpenIddictServerOptions>>(x => x.CurrentValue == serverOptions);
        return new SignatureTokenIssuer(serverOptionsMonitor, signingKeyProvider);
    }
}
