using System.Collections.Generic;
using UnityEngine;

namespace Game.Market.Logic
{
    public sealed class LayoutObject
    {
        public string Id;
        public string Kind;
        public string Asset;
        /// <summary>Pivot in world units: x right, y up, one unit per tile.</summary>
        public Vector2 Pivot;
        /// <summary>The record's other fields (sprite, label, drift_px_s, alpha …).</summary>
        public Dictionary<string, object> Extra = new Dictionary<string, object>();

        public string Str(string key) => Extra.TryGetValue(key, out var v) ? v as string : null;

        public float Num(string key, float fallback) => Extra.TryGetValue(key, out var v) && v is double d ? (float)d : fallback;
    }

    /// <summary>A walk-off edge that travels to another district.</summary>
    public sealed class LayoutExit
    {
        public string Id;
        public Rect Rect;
        public string To;
        /// <summary>Arrival feet in the destination's map tiles (top-left origin, y down); convert with that district's layout.</summary>
        public Vector2 ArriveTile;
        public Vector2 Facing;
    }

    /// <summary>The market map from <c>market-map.json</c>, converted to world units (y up, the map's top edge at y = height).</summary>
    public sealed class MarketLayout
    {
        public int Width;
        public int Height;
        public bool[,] Solid;
        /// <summary>Bay water cells ('~'), solid and drawn with the water tiles.</summary>
        public bool[,] Water;
        /// <summary>Stone steps or boardwalk cells ('=').</summary>
        public bool[,] Steps;
        public Vector2 Spawn;
        public Vector2 SpawnFacing = Vector2.down;
        public Vector2 EntryWalkTo;
        public string District = MarketDistricts.RainAlley;
        public string Name = "Rain Alley";
        public string GroundTiles = "tiles-ground";
        public string FacadeTiles = "tiles-facade";
        /// <summary>Painted tile indices per cell (world cell order, −1 = none), when the fixture carries them.</summary>
        public int[,] GroundPaint, FacadePaint;
        public readonly List<LayoutExit> Exits = new List<LayoutExit>();
        public readonly List<LayoutObject> Objects = new List<LayoutObject>();
        public readonly Dictionary<string, List<Vector2>> WalkerPaths = new Dictionary<string, List<Vector2>>();

        public static MarketLayout Parse(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var layout = new MarketLayout
            {
                Width = (int)(double)root["width_tiles"],
                Height = (int)(double)root["height_tiles"],
            };
            var rows = (List<object>)root["rows"];
            layout.Solid = new bool[layout.Width, layout.Height];
            layout.Water = new bool[layout.Width, layout.Height];
            layout.Steps = new bool[layout.Width, layout.Height];
            for (var ty = 0; ty < layout.Height; ty++)
            {
                var row = (string)rows[ty];
                for (var tx = 0; tx < layout.Width; tx++)
                {
                    var c = tx < row.Length ? row[tx] : '#';
                    var cy = layout.Height - 1 - ty;
                    layout.Solid[tx, cy] = c == '#' || c == '~';
                    layout.Water[tx, cy] = c == '~';
                    layout.Steps[tx, cy] = c == '=';
                }
            }
            layout.Spawn = layout.ToWorld((List<object>)root["player_spawn"]);
            layout.EntryWalkTo = root.TryGetValue("player_entry_walk_to", out var walk) ? layout.ToWorld((List<object>)walk) : layout.Spawn;
            if (root.TryGetValue("player_spawn_facing", out var sf)) layout.SpawnFacing = Facing(sf as string);
            if (root.TryGetValue("district", out var dist)) layout.District = (string)dist;
            if (root.TryGetValue("name", out var nm)) layout.Name = (string)nm;
            if (root.TryGetValue("tilesets", out var ts) && ts is Dictionary<string, object> tsd)
            {
                layout.GroundTiles = (string)tsd["ground"];
                layout.FacadeTiles = (string)tsd["facade"];
            }
            layout.GroundPaint = layout.Paint(root, "ground_tiles");
            layout.FacadePaint = layout.Paint(root, "facade_tiles");
            if (root.TryGetValue("exits", out var ex))
                foreach (Dictionary<string, object> e in (List<object>)ex)
                {
                    var r = (List<object>)e["rect_tiles"];
                    float x = (float)(double)r[0], y = (float)(double)r[1], w = (float)(double)r[2], h = (float)(double)r[3];
                    layout.Exits.Add(new LayoutExit
                    {
                        Id = (string)e["id"], To = (string)e["to"],
                        ArriveTile = new Vector2((float)(double)((List<object>)e["arrive_at"])[0], (float)(double)((List<object>)e["arrive_at"])[1]),
                        Facing = Facing(e.TryGetValue("facing", out var f) ? f as string : null),
                        Rect = new Rect(x, layout.Height - (y + h), w, h),
                    });
                }
            foreach (Dictionary<string, object> o in (List<object>)root["objects"])
            {
                var lo = new LayoutObject
                {
                    Id = (string)o["id"], Kind = (string)o["kind"], Asset = (string)o["asset"],
                    Pivot = layout.ToWorld((List<object>)o["pivot"]),
                };
                foreach (var kv in o) if (kv.Key != "id" && kv.Key != "kind" && kv.Key != "asset" && kv.Key != "pivot") lo.Extra[kv.Key] = kv.Value;
                layout.Objects.Add(lo);
            }
            foreach (var kv in (Dictionary<string, object>)root["walker_paths"])
            {
                var pts = new List<Vector2>();
                foreach (List<object> p in (List<object>)kv.Value) pts.Add(layout.ToWorld(p));
                layout.WalkerPaths[kv.Key] = pts;
            }
            return layout;
        }

        static Vector2 Facing(string f) => f == "left" ? Vector2.left : f == "right" ? Vector2.right : f == "up" ? Vector2.up : Vector2.down;

        int[,] Paint(Dictionary<string, object> root, string key)
        {
            if (!root.TryGetValue(key, out var v) || !(v is List<object> rows)) return null;
            var grid = new int[Width, Height];
            for (var ty = 0; ty < Height && ty < rows.Count; ty++)
            {
                var row = (List<object>)rows[ty];
                for (var tx = 0; tx < Width && tx < row.Count; tx++) grid[tx, Height - 1 - ty] = (int)(double)row[tx];
            }
            return grid;
        }

        public bool IsWater(int cx, int cy) => cx >= 0 && cy >= 0 && cx < Width && cy < Height && Water[cx, cy];

        Vector2 ToWorld(List<object> p) => new Vector2((float)(double)p[0], Height - (float)(double)p[1]);

        /// <summary>Converts a map tile coordinate (top-left origin, y down) to world units.</summary>
        public Vector2 TileToWorld(float tx, float ty) => new Vector2(tx, Height - ty);

        public bool IsSolidCell(int cx, int cy) => cx < 0 || cy < 0 || cx >= Width || cy >= Height || Solid[cx, cy];

        public LayoutObject Find(string id) => Objects.Find(o => o.Id == id);
    }
}
