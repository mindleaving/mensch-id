using System;
using System.Text.Json.Serialization;

namespace Mensch.Id.API.Models.ExternalServices;

public class ServiceChallengeCreationResponse
{
    [JsonPropertyName("challenge_id")]
    public string ChallengeId { get; set; }

    [JsonPropertyName("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [JsonPropertyName("app_link")]
    public string AppLink { get; set; }
}
