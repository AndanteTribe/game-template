using System;
using Microsoft.CodeAnalysis;

namespace GameTemplate.RootNamespace.Analyzer.Utils;

internal static class NamespaceExtensions
{
    public static bool MatchesNamespace(this INamespaceSymbol space, ReadOnlySpan<char> name)
    {
        for (var current = space; !current.IsGlobalNamespace; current = current.ContainingNamespace)
        {
            var separator = name.LastIndexOf('.');
            var segment = separator < 0 ? name : name.Slice(separator + 1);
            if (!segment.SequenceEqual(current.Name.AsSpan()))
            {
                return false;
            }
            name = separator < 0 ? default : name.Slice(0, separator);
        }
        return name.IsEmpty;
    }
}