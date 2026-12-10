using System.Text.Json;
using System.Text.Json.Serialization;

namespace Verdant.Contracts;

/// <summary>One JSON convention shared by the API and every client (enums travel as strings).</summary>
public static class VerdantJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    public static void Apply(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter());
    }

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Apply(options);
        return options;
    }
}
