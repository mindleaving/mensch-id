using Mensch.Id.API.Workflow.Signing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Mensch.Id.API.Setups;

public class SigningSetup : ISetup
{
    public void Run(
        IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<SigningKeySettings>()
            .Bind(configuration.GetSection(SigningKeySettings.AppSettingsSectionName))
            .Validate(
                settings => SigningKeyEncryptor.IsValidEncryptionKey(settings.PrivateKeyEncryptionKey),
                SigningKeyEncryptor.BuildInvalidKeyMessage())
            .ValidateOnStart();
        services.AddSingleton<SigningKeyEncryptor>();
        services.AddScoped<SigningKeyProvider>();
        services.AddScoped<SignatureTokenIssuer>();
        services.AddScoped<SignatureVerifier>();
        services.AddSingleton<SignatureRequestDataCleanupService>();
        services.AddHostedService(provider => provider.GetRequiredService<SignatureRequestDataCleanupService>());
    }
}
