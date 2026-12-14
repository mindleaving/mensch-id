using System;
using System.Text.Json.Serialization;

namespace Mensch.Id.API.Models.ExternalServices;

public class ExternalServiceRegistrationResponse : ExternalServiceCredentials
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }
}
