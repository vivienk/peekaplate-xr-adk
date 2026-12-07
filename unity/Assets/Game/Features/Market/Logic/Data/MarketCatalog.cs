using System.Collections.Generic;

namespace Game.Market.Logic
{
    public sealed class DishRecord
    {
        public string Id;
        public string Name;
        public bool Sample;
        public string Price;
        public string Description;
        public List<string> Ingredients = new List<string>();
        public List<string> Allergens = new List<string>();
        public bool Vegetarian;
        public bool Vegan;
        public bool GlutenFree;
        public int Spicy;
        public string Image;
        /// <summary>The dish's 3D model (package path of the OBJ), or null when it has none.</summary>
        public string Xr;
        public float XrScale = 1f;
        public RestaurantRecord Restaurant;
        /// <summary>Index inside its restaurant's menu.</summary>
        public int Index;
        /// <summary>Index across the whole file (0–31), used by the Market code and the XR order code.</summary>
        public int GlobalIndex;
    }

    public sealed class RestaurantRecord
    {
        public string Id;
        public string Name;
        public string Cuisine;
        public List<string> Palette = new List<string>();
        public string Emblem;
        public string Stamp;
        public string StampEmpty;
        public string Storefront;
        public string District;
        public string Xr;
        public List<DishRecord> Dishes = new List<DishRecord>();
    }

    /// <summary>The restaurant records from <c>restaurants.json</c>. Screens read this list; none hard-codes three.</summary>
    public sealed class MarketCatalog
    {
        public readonly List<RestaurantRecord> Restaurants = new List<RestaurantRecord>();
        /// <summary>Every dish in file order (the dish index).</summary>
        public readonly List<DishRecord> AllDishes = new List<DishRecord>();
        readonly Dictionary<string, DishRecord> dishes = new Dictionary<string, DishRecord>();

        public static MarketCatalog Parse(string json)
        {
            var catalog = new MarketCatalog();
            foreach (Dictionary<string, object> r in (List<object>)MiniJson.Parse(json))
            {
                var rec = new RestaurantRecord
                {
                    Id = Str(r, "id"), Name = Str(r, "name"), Cuisine = Str(r, "cuisine"),
                    Emblem = Str(r, "emblem"), Stamp = Str(r, "stamp"), StampEmpty = Str(r, "stampEmpty"),
                    Storefront = Str(r, "storefront"), District = Str(r, "district") ?? "d1-rain-alley", Xr = Str(r, "xr"),
                };
                rec.Palette.AddRange(Strings(r, "palette"));
                var i = 0;
                foreach (Dictionary<string, object> d in (List<object>)r["dishes"])
                {
                    var diet = d.TryGetValue("dietary", out var dv) ? dv as Dictionary<string, object> : null;
                    var dish = new DishRecord
                    {
                        Id = Str(d, "id"), Name = Str(d, "name"), Sample = d.TryGetValue("sample", out var s) && s is bool b && b,
                        Price = Str(d, "price"), Description = Str(d, "description"), Image = Str(d, "image"),
                        Restaurant = rec, Index = i++, GlobalIndex = catalog.AllDishes.Count,
                    };
                    if (d.TryGetValue("xr", out var xr) && xr is Dictionary<string, object> xrd)
                    {
                        dish.Xr = Str(xrd, "model");
                        if (xrd.TryGetValue("previewScale", out var ps) && ps is double psd) dish.XrScale = (float)psd;
                    }
                    dish.Ingredients.AddRange(Strings(d, "ingredients"));
                    dish.Allergens.AddRange(Strings(d, "allergens"));
                    if (diet != null)
                    {
                        dish.Vegetarian = diet.TryGetValue("vegetarian", out var v) && v is bool vb && vb;
                        dish.Vegan = diet.TryGetValue("vegan", out var vg) && vg is bool vgb && vgb;
                        dish.GlutenFree = diet.TryGetValue("glutenFree", out var gf) && gf is bool gfb && gfb;
                        dish.Spicy = diet.TryGetValue("spicy", out var sp) && sp is double spd ? (int)spd : 0;
                    }
                    rec.Dishes.Add(dish);
                    catalog.AllDishes.Add(dish);
                    catalog.dishes[dish.Id] = dish;
                }
                catalog.Restaurants.Add(rec);
            }
            return catalog;
        }

        public DishRecord Dish(string id) => id != null && dishes.TryGetValue(id, out var d) ? d : null;

        public RestaurantRecord Restaurant(string id) => Restaurants.Find(r => r.Id == id);

        public List<RestaurantRecord> InDistrict(string district) => Restaurants.FindAll(r => r.District == district);

        public List<string> RestaurantIds() => Restaurants.ConvertAll(r => r.Id);

        public List<string> DishIds() => AllDishes.ConvertAll(d => d.Id);

        static string Str(Dictionary<string, object> d, string key) => d.TryGetValue(key, out var v) ? v as string : null;

        static IEnumerable<string> Strings(Dictionary<string, object> d, string key)
        {
            if (!d.TryGetValue(key, out var v) || !(v is List<object> list)) yield break;
            foreach (var o in list) yield return o as string;
        }
    }
}
