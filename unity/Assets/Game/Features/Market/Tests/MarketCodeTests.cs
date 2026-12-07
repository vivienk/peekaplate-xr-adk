using System.Collections.Generic;
using Game.Market.Logic;
using NUnit.Framework;

namespace Game.Market.Tests
{
    /// <summary>The Market code and XR order code against the GDD's worked examples.</summary>
    public sealed class MarketCodeTests
    {
        static MarketSave WorkedExample()
        {
            var s = new MarketSave();
            s.Stamps[0] = s.Stamps[1] = true;
            s.Finds[0] = s.Finds[1] = s.Finds[2] = true;
            s.Tasting[1] = true; // r1-2
            s.Tasting[7] = true; // r2-4 (r1 has dishes 0–3, r2 4–8)
            s.Coat = 2;          // Teal
            s.Hat = 1;           // Bucket hat
            s.Orders = 1;
            s.VisitedSteps = true;
            return s;
        }

        [Test]
        public void WorkedExampleEncodes() => Assert.AreEqual("E1R000-021000-00J31T", MarketCodes.EncodeMarket(WorkedExample()));

        [Test]
        public void NewMarketEncodes() => Assert.AreEqual("800000-000000-000020", MarketCodes.EncodeMarket(new MarketSave()));

        [Test]
        public void DecodeRestoresEveryField()
        {
            var s = WorkedExample();
            s.GrandFinale = true;
            s.VisitedPier = true;
            s.Orders = 15;
            s.Coat = 7;
            s.Hat = 3;
            s.Finds[27] = true;
            s.Tasting[31] = true;
            s.Stamps[6] = true;
            var d = MarketCodes.DecodeMarket(MarketCodes.EncodeMarket(s));
            Assert.IsNotNull(d);
            CollectionAssert.AreEqual(s.Stamps, d.Stamps);
            CollectionAssert.AreEqual(s.Finds, d.Finds);
            CollectionAssert.AreEqual(s.Tasting, d.Tasting);
            Assert.AreEqual(s.Coat, d.Coat);
            Assert.AreEqual(s.Hat, d.Hat);
            Assert.AreEqual(s.GrandFinale, d.GrandFinale);
            Assert.AreEqual(s.Orders, d.Orders);
            Assert.AreEqual(s.VisitedSteps, d.VisitedSteps);
            Assert.AreEqual(s.VisitedPier, d.VisitedPier);
        }

        /// <summary>
        /// Every one-character change is rejected, except those the GDD's checksum cannot see: a bit worth v in byte i adds
        /// v × (i + 1), which is 0 mod 512 for the top bit of byte 3 (payload bit 24, find charm-blossom) and the top two bits of
        /// byte 7 (bits 56–57, Tasting List dishes 19–20). Flipping only those keeps the checksum, and a change to character 16 that flips payload bit 80 together with checksum bits
        /// can land on another valid code; every other one-character change is caught.
        /// </summary>
        [Test]
        public void EveryOneCharacterChangeIsRejected()
        {
            var code = MarketCodes.Normalise(MarketCodes.EncodeMarket(WorkedExample()));
            for (var i = 0; i < code.Length; i++)
                foreach (var c in MarketCodes.Alphabet)
                {
                    if (c == code[i]) continue;
                    var bad = code.Substring(0, i) + c + code.Substring(i + 1);
                    var flipped = MarketCodes.Alphabet.IndexOf(c) ^ MarketCodes.Alphabet.IndexOf(code[i]);
                    var blind = (i == 4 && flipped == 1) || (i == 11 && (flipped & ~12) == 0);
                    // Character 16 mixes payload bit 80 with checksum bits; such a change can land on another valid code.
                    var mixed = i == 16 && (flipped & 16) != 0 && (flipped & 15) != 0;
                    if (blind) Assert.IsNotNull(MarketCodes.DecodeMarket(bad), bad);
                    else if (!mixed) Assert.IsNull(MarketCodes.DecodeMarket(bad), bad);
                }
            Assert.IsNull(MarketCodes.DecodeMarket("E1R000-021000-00J31Z"));
            Assert.IsNull(MarketCodes.DecodeMarket("E1R000-021000-00J31"));
        }

        [Test]
        public void TypedCodesAreNormalised()
        {
            Assert.IsNotNull(MarketCodes.DecodeMarket("e1r000 021000 00j31t"));
            Assert.AreEqual("1100V", MarketCodes.Normalise("i-L o-O u"));
            Assert.AreEqual('E', MarketCodes.NormaliseChar('e'));
            Assert.AreEqual('\0', MarketCodes.NormaliseChar('-'));
            Assert.AreEqual('?', MarketCodes.NormaliseChar('#'));
        }

        [Test]
        public void XrOrderCodesMatchTheExamples()
        {
            Assert.AreEqual("BDG00-00008", MarketCodes.EncodeOrder(new List<(int, int)> { (27, 2), (16, 1) }));
            Assert.AreEqual("60000-00006", MarketCodes.EncodeOrder(new List<(int, int)> { (16, 1) }));
            Assert.AreEqual("E0KER-00007", MarketCodes.EncodeOrder(new List<(int, int)> { (16, 1), (19, 2), (27, 1) }));
        }
    }
}
