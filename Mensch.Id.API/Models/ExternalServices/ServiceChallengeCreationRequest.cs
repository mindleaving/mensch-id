using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Mensch.Id.API.Models.ExternalServices;

public class ServiceChallengeCreationRequest : ExternalServiceCredentials
{
    [Required]
    [JsonPropertyName("mensch_id")]
    public string MenschId { get; set; }

    [Required]
    [MaxLength(2000)]
    [JsonPropertyName("description")]
    public string Description { get; set; }

    [MaxLength(512)]
    [JsonPropertyName("state")]
    public string State { get; set; }
}
