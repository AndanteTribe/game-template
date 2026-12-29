using GameTemplate.RootNamespace.Domain.Common.Interfaces;
using GameTemplate.RootNamespace.Infrastructure.Shared.Common;
using GameTemplate.RootNamespace.Presentation.Common.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace GameTemplate.RootNamespace.Framework.System;

public sealed class SystemLifetimeScope : LifetimeScope
{
    protected override void Awake()
    {
        // Complete system initialization here before building the container.
        base.Awake();
    }

    protected override void Configure(IContainerBuilder builder)
    {
        // Register application-wide services here.
        _ = builder.Register<IRandom>(static _ => new RandomProvider(NRandom.RandomEx.Create()), Lifetime.Scoped);
        _ = builder.Register<SceneController>(Lifetime.Singleton);
        _ = builder.RegisterEntryPoint<SystemEntryPoint>();
    }
}