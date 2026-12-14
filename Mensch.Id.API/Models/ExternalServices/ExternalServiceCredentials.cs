using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Mensch.Id.API.Models.ExternalServices;

public class ExternalServiceCredentials
{
    [Required]
    [JsonPropertyName("client_id")]
    public Guid ClientId { get; set; }

    [Required]
    [MaxLength(200)]
    [JsonPropertyName("client_secret")]
    public string ClientSecret { get; set; }
}
