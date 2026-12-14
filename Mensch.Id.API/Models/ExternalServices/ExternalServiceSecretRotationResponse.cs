using System.Text.Json.Serialization;

namespace Mensch.Id.API.Models.ExternalServices;

public class ExternalServiceSecretRotationResponse
{
    [JsonPropertyName("client_secret")]
    public string ClientSecret { get; set; }
}
