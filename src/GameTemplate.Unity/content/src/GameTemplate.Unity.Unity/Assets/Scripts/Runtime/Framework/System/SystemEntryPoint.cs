using System.Threading;
using Cysharp.Threading.Tasks;
using VContainer.Unity;

namespace GameTemplate.RootNamespace.Framework.System;

public sealed class SystemEntryPoint : IAsyncStartable
{
    public UniTask StartAsync(CancellationToken cancellation = default)
    {
        // Add application startup tasks here.
        return UniTask.CompletedTask;
    }
}