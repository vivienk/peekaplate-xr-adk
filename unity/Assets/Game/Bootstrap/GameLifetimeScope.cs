using Nimble.Messaging;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Game.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class GameLifetimeScope : LifetimeScope
    {
        protected override void Configure(
            IContainerBuilder builder)
        {
            builder
                .Register<EventBus>(Lifetime.Singleton)
                .As<IEventBus>();
        }
    }
}
