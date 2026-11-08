using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameTemplate.Unity.Initializer;

internal sealed class UnityProjectManifest
{
    [JsonPropertyName("dependencies")]
    public required Dictionary<string, string> Dependencies { get; init; }

    [JsonPropertyName("scopedRegistries")]
    public List<UnityScopedRegistry>? ScopedRegistries { get; set; }

    // Preserve unmodeled manifest properties when rewriting the original JSON.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; set; }
}

internal sealed class UnityScopedRegistry
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("url")]
    public required string Url { get; init; }

    [JsonPropertyName("scopes")]
    public required List<string> Scopes { get; init; }

    // Preserve unmodeled registry properties when rewriting the original JSON.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; set; }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(UnityProjectManifest))]
internal partial class UnityProjectManifestJsonContext : JsonSerializerContext
{
}
