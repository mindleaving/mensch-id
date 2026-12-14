using System.Text.Json.Serialization;

namespace Mensch.Id.API.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthenticationErrorType
    {
        Unknown = 0,
        InvalidUserOrPassword = 2,
        AuthenticationMethodNotAvailable = 3,
        EmailNotVerified = 4,
        AccountLocked = 5,
        AccountDeactivated = 6
    }
}