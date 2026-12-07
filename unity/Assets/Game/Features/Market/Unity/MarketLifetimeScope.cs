using Game.Market.Logic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Game.Market.Unity
{
    /// <summary>Composes the market session: data from the package fixtures, session progress and the director.</summary>
    public sealed class MarketLifetimeScope : LifetimeScope
    {
        [SerializeField] MarketDirector director;

        protected override void Configure(IContainerBuilder builder)
        {
            var art = new MarketArt();
            var catalog = MarketCatalog.Parse(art.Json("restaurants"));
            builder.RegisterInstance(art);
            builder.RegisterInstance(catalog);
            builder.RegisterInstance(MarketLayout.Parse(art.Json("market-map")));
            builder.RegisterInstance(new MarketProgress(catalog.Restaurants.Count));
            builder.RegisterInstance(new PlayerOptions());
            builder.RegisterComponent(director != null ? director : GetComponent<MarketDirector>());
        }
    }
}
