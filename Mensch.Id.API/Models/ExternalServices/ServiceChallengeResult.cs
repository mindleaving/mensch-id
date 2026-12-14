using System.Text.Json.Serialization;

namespace Mensch.Id.API.Models.ExternalServices;

public class ServiceChallengeResult
{
    [JsonPropertyName("challenge_id")]
    public string ChallengeId { get; set; }

    [JsonPropertyName("status")]
    public ServiceChallengeResultStatus Status { get; set; }

    [JsonPropertyName("result_token")]
    public string ResultToken { get; set; }
}
