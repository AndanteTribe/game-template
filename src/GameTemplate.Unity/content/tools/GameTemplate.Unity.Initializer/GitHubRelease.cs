using System.Text.Json.Serialization;

namespace GameTemplate.Unity.Initializer;

internal sealed class GitHubRelease
{
    [JsonPropertyName("tag_name")]
    public required string TagName { get; init; }
}

[JsonSerializable(typeof(GitHubRelease))]
internal partial class InitializerJsonContext : JsonSerializerContext
{
}