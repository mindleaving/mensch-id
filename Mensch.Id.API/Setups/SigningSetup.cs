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
        services.Configure<SigningKeySettings>(configuration.GetSection(SigningKeySettings.AppSettingsSectionName));
        services.AddSingleton<SigningKeyEncryptor>();
        services.AddScoped<SigningKeyProvider>();
        services.AddScoped<SignatureTokenIssuer>();
        services.AddScoped<SignatureVerifier>();
        services.AddSingleton<SignatureRequestDataCleanupService>();
        services.AddHostedService(provider => provider.GetRequiredService<SignatureRequestDataCleanupService>());
    }
}
