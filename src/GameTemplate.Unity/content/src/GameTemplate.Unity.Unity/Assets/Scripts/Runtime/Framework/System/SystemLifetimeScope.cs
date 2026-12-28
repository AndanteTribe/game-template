using GameTemplate.Unity.Domain.Common.Interfaces;
using GameTemplate.Unity.Infrastructure.Shared.Common;
using GameTemplate.Unity.Presentation.Common.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace GameTemplate.Unity.Framework.System;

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