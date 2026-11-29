using System.Linq;
using NUnit.Framework;

namespace Palatro.Core.Tests
{
    public class OfferGeneratorTests
    {
        [Test]
        public void MinScore_FollowsTheDesignCurve()
        {
            // Las 8 notas del documento salen de 9.000 × 1,75 por oferta, redondeado.
            long[] expected = { 9_000, 16_000, 28_000, 48_000, 84_000, 150_000, 260_000, 450_000 };
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], OfferGenerator.MinScore(i / 3 + 1, (OfferTier)(i % 3)), $"oferta {i + 1}");
        }

        [Test]
        public void MinScore_KeepsGrowingForever()
        {
            long previous = 0;
            for (int ante = 1; ante <= 40; ante++)
                foreach (OfferTier tier in new[] { OfferTier.Small, OfferTier.Big, OfferTier.Boss })
                {
                    long score = OfferGenerator.MinScore(ante, tier);
                    Assert.GreaterOrEqual(score, previous);
                    Assert.Greater(score, 0);
                    previous = score;
                }
        }

        [Test]
        public void Ante_HasPochaTochaAndATrapBoss()
        {
            var gen = new OfferGenerator();
            for (int seed = 0; seed < 50; seed++)
            {
                var ante = gen.CreateAnte(2, new System.Random(seed), OfferModifier.None);
                CollectionAssert.AreEqual(new[] { OfferTier.Small, OfferTier.Big, OfferTier.Boss }, ante.Select(o => o.Tier));
                Assert.AreEqual(OfferModifier.None, ante[0].Modifier);
                Assert.AreEqual(OfferModifier.None, ante[1].Modifier);
                Assert.AreNotEqual(OfferModifier.None, ante[2].Modifier);
                Assert.IsTrue(ante.All(o => o.Ante == 2));
                Assert.Less(ante[0].MinScore, ante[1].MinScore);
                Assert.Less(ante[1].MinScore, ante[2].MinScore);
            }
        }

        [Test]
        public void ResourceTraps_OnlyFromAnte3()
        {
            var gen = new OfferGenerator();
            for (int seed = 0; seed < 300; seed++)
            {
                var early = gen.CreateAnte(seed % 2 + 1, new System.Random(seed), OfferModifier.None)[2].Modifier;
                Assert.AreNotEqual(OfferModifier.SevenPhaseProcess, early);
                Assert.AreNotEqual(OfferModifier.WeAreAFamily, early);
            }
            bool seenLate = Enumerable.Range(0, 300).Any(seed =>
            {
                var m = gen.CreateAnte(3, new System.Random(seed), OfferModifier.None)[2].Modifier;
                return m == OfferModifier.SevenPhaseProcess || m == OfferModifier.WeAreAFamily;
            });
            Assert.IsTrue(seenLate);
        }

        [Test]
        public void Boss_DoesNotRepeatThePreviousTrap()
        {
            var gen = new OfferGenerator();
            for (int seed = 0; seed < 200; seed++)
            {
                var boss = gen.CreateAnte(4, new System.Random(seed), OfferModifier.ReadsBottomUp)[2];
                Assert.AreNotEqual(OfferModifier.ReadsBottomUp, boss.Modifier);
            }
        }

        [Test]
        public void BlueCollarOffers_AskForLittleEducation()
        {
            Assert.AreEqual(20, OfferGenerator.RequiredEducation(OfferTier.Small, Sector.Sales));
            Assert.AreEqual(30, OfferGenerator.RequiredEducation(OfferTier.Big, Sector.Operations));
            Assert.AreEqual(0, OfferGenerator.RequiredEducation(OfferTier.Small, Sector.Technology));
            Assert.AreEqual(0, OfferGenerator.RequiredEducation(OfferTier.Boss, Sector.Sales));
        }

        [Test]
        public void FixedOffers_RepeatInGroupsOfThree()
        {
            var a = new Offer("A", Sector.Sales, 1);
            var b = new Offer("B", Sector.Sales, 2);
            var source = new FixedOffers(a, b);
            var ante1 = source.CreateAnte(1, null, OfferModifier.None);
            var ante2 = source.CreateAnte(2, null, OfferModifier.None);
            CollectionAssert.AreEqual(new[] { "A", "B", "A" }, ante1.Select(o => o.Company));
            CollectionAssert.AreEqual(new[] { "B", "A", "B" }, ante2.Select(o => o.Company));
            Assert.AreEqual(OfferTier.Boss, ante1[2].Tier);
        }
    }
}
