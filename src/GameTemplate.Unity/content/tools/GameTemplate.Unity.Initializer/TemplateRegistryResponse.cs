using System.Text.Json.Serialization;

namespace GameTemplate.Unity.Initializer;

internal sealed class TemplateRegistryResponse
{
    [JsonPropertyName("versions")]
    public required Dictionary<string, TemplateVersion> Versions { get; init; }
}

internal sealed class TemplateVersion
{
    [JsonPropertyName("unity")]
    public Version? Unity { get; init; }

    [JsonPropertyName("dist")]
    public TemplateDistribution? Dist { get; init; }
}

internal sealed class TemplateDistribution
{
    [JsonPropertyName("shasum")]
    public required string Shasum { get; init; }

    [JsonPropertyName("tarball")]
    public required Uri Tarball { get; init; }
}

[JsonSerializable(typeof(TemplateRegistryResponse))]
internal partial class InitializerJsonContext : JsonSerializerContext
{
}
