using System.Text.Json;
using System.Text.Json.Serialization;

namespace eQ.ApiInfrastructure;

/// <summary>Creates serializer options for the stable API response contract.</summary>
public static class ApiJsonSerializerOptions
{
    /// <summary>Creates a new serializer-options instance.</summary>
    /// <returns>Options configured for the public API contract.</returns>
    public static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}

