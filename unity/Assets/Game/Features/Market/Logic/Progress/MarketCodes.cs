using System.Collections.Generic;
using System.Text;

namespace Game.Market.Logic
{
    /// <summary>The fields carried by a Market code (GDD, Market code).</summary>
    public sealed class MarketSave
    {
        public readonly bool[] Stamps = new bool[7];
        public readonly bool[] Finds = new bool[28];
        public readonly bool[] Tasting = new bool[32];
        public int Coat;
        public int Hat;
        public bool GrandFinale;
        public int Orders;
        public bool VisitedSteps;
        public bool VisitedPier;
    }

    /// <summary>The Market code (18 characters) and the XR order code (10 characters), both Crockford base32.</summary>
    public static class MarketCodes
    {
        public const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        // ---------- Market code ----------

        public static string EncodeMarket(MarketSave s)
        {
            var bits = new List<bool>(90);
            Put(bits, 1, 2); // version 01
            foreach (var b in s.Stamps) bits.Add(b);
            foreach (var b in s.Finds) bits.Add(b);
            foreach (var b in s.Tasting) bits.Add(b);
            Put(bits, s.Coat, 3);
            Put(bits, s.Hat, 2);
            bits.Add(s.GrandFinale);
            Put(bits, s.Orders > 15 ? 15 : s.Orders, 4);
            bits.Add(s.VisitedSteps);
            bits.Add(s.VisitedPier);
            Put(bits, MarketChecksum(bits), 9);
            return Group(ToBase32(bits), 6);
        }

        /// <summary>Normalises and checks a typed code; returns null when it is a bad code.</summary>
        public static MarketSave DecodeMarket(string input)
        {
            var text = Normalise(input);
            if (text == null || text.Length != 18) return null;
            var bits = FromBase32(text);
            var payload = bits.GetRange(0, 81);
            if (Read(bits, 81, 9) != MarketChecksum(payload)) return null;
            if (Read(bits, 0, 2) != 1) return null;
            var s = new MarketSave();
            var i = 2;
            for (var k = 0; k < 7; k++) s.Stamps[k] = bits[i++];
            for (var k = 0; k < 28; k++) s.Finds[k] = bits[i++];
            for (var k = 0; k < 32; k++) s.Tasting[k] = bits[i++];
            s.Coat = Read(bits, i, 3); i += 3;
            s.Hat = Read(bits, i, 2); i += 2;
            s.GrandFinale = bits[i++];
            s.Orders = Read(bits, i, 4); i += 4;
            s.VisitedSteps = bits[i++];
            s.VisitedPier = bits[i];
            if (s.Coat > 7 || s.Hat > 3) return null;
            return s;
        }

        /// <summary>The 81 payload bits plus 7 zero bits as 11 bytes; Σ bᵢ × (i + 1) mod 512.</summary>
        static int MarketChecksum(List<bool> payload)
        {
            var sum = 0;
            for (var b = 0; b < 11; b++)
            {
                var v = 0;
                for (var k = 0; k < 8; k++)
                {
                    var idx = b * 8 + k;
                    v = (v << 1) | (idx < 81 && payload[idx] ? 1 : 0);
                }
                sum += v * (b + 1);
            }
            return sum % 512;
        }

        /// <summary>Uppercase; I/L → 1, O → 0, U → V; dashes and spaces dropped. Null when another character is left.</summary>
        public static string Normalise(string input)
        {
            if (input == null) return null;
            var sb = new StringBuilder();
            foreach (var raw in input)
            {
                var c = NormaliseChar(raw);
                if (c == '\0') continue;
                if (c == '?') return null;
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>One typed character: the alphabet character it stands for, '\0' to ignore it, '?' when it is not part of a code.</summary>
        public static char NormaliseChar(char raw)
        {
            if (raw == '-' || raw == ' ') return '\0';
            var c = char.ToUpperInvariant(raw);
            if (c == 'I' || c == 'L') c = '1';
            else if (c == 'O') c = '0';
            else if (c == 'U') c = 'V';
            return Alphabet.IndexOf(c) >= 0 ? c : '?';
        }

        // ---------- XR order code ----------

        /// <summary>Lines of (dish index 0–31, qty 1–3), at most 6, as XXXXX-XXXXX.</summary>
        public static string EncodeOrder(IReadOnlyList<(int dish, int qty)> lines)
        {
            var bits = new List<bool>(50);
            var n = lines.Count > 6 ? 6 : lines.Count;
            Put(bits, n, 3);
            for (var i = 0; i < n; i++)
            {
                Put(bits, lines[i].dish & 31, 5);
                Put(bits, (lines[i].qty - 1) & 3, 2);
            }
            while (bits.Count < 45) bits.Add(false);
            var sum = 0;
            for (var g = 0; g < 9; g++) sum += Read(bits, g * 5, 5);
            Put(bits, sum % 32, 5);
            return Group(ToBase32(bits), 5);
        }

        // ---------- bits ----------

        static void Put(List<bool> bits, int value, int count)
        {
            for (var i = count - 1; i >= 0; i--) bits.Add(((value >> i) & 1) == 1);
        }

        static int Read(List<bool> bits, int start, int count)
        {
            var v = 0;
            for (var i = 0; i < count; i++) v = (v << 1) | (bits[start + i] ? 1 : 0);
            return v;
        }

        static string ToBase32(List<bool> bits)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < bits.Count; i += 5) sb.Append(Alphabet[Read(bits, i, 5)]);
            return sb.ToString();
        }

        static List<bool> FromBase32(string text)
        {
            var bits = new List<bool>(text.Length * 5);
            foreach (var c in text) Put(bits, Alphabet.IndexOf(c), 5);
            return bits;
        }

        static string Group(string s, int size)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < s.Length; i++)
            {
                if (i > 0 && i % size == 0) sb.Append('-');
                sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }

    /// <summary>The Order Tray: up to 6 lines of {dish, qty 1–3} in the order they were added.</summary>
    public sealed class OrderTray
    {
        public const int MaxLines = 6;
        public const int MaxQty = 3;

        public sealed class Line
        {
            public DishRecord Dish;
            public int Qty;
        }

        readonly List<Line> lines = new List<Line>();
        public IReadOnlyList<Line> Lines => lines;
        public int Count => lines.Count;
        public bool Full => lines.Count >= MaxLines;
        public event System.Action Changed;

        public int QtyOf(DishRecord dish)
        {
            var l = lines.Find(x => x.Dish == dish);
            return l?.Qty ?? 0;
        }

        /// <summary>Adds a new line at qty 1; false when the dish is already there or the tray is full.</summary>
        public bool Add(DishRecord dish)
        {
            if (dish == null || QtyOf(dish) > 0 || Full) return false;
            lines.Add(new Line { Dish = dish, Qty = 1 });
            Changed?.Invoke();
            return true;
        }

        /// <summary>Raises (+1) or lowers (−1) the quantity; at 1, lowering removes the line. Returns the new qty (0 = removed), or −1 when nothing changed.</summary>
        public int Step(DishRecord dish, int delta)
        {
            var l = lines.Find(x => x.Dish == dish);
            if (l == null) return -1;
            var q = l.Qty + delta;
            if (q > MaxQty) return -1;
            if (q <= 0) lines.Remove(l);
            else l.Qty = q;
            Changed?.Invoke();
            return q <= 0 ? 0 : q;
        }

        public bool Remove(DishRecord dish)
        {
            var removed = lines.RemoveAll(x => x.Dish == dish) > 0;
            if (removed) Changed?.Invoke();
            return removed;
        }

        public void Clear()
        {
            lines.Clear();
            Changed?.Invoke();
        }

        public List<(int dish, int qty)> CodeLines()
        {
            var list = new List<(int, int)>();
            foreach (var l in lines) list.Add((l.Dish.GlobalIndex, l.Qty));
            return list;
        }
    }
}
