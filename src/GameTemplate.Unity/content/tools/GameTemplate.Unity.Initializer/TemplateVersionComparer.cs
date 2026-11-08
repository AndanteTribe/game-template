using NuGet.Versioning;

namespace GameTemplate.Unity.Initializer;

internal static class TemplateVersionComparer
{
    public static int Compare(string version, string otherVersion) =>
        VersionComparer.VersionRelease.Compare(NuGetVersion.Parse(version), NuGetVersion.Parse(otherVersion));
}
