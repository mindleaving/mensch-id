using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mensch.Id.API.Test.TestInfrastructure;

public static class ApiJsonSerializerOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerOptions.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
