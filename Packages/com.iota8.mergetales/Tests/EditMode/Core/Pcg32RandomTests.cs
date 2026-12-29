using MergeTales.Core.Random;
using MergeTales.Core.Time;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    public sealed class Pcg32RandomTests
    {
        // Reference vectors from pcg32_srandom_r(42, 54) / pcg-c.
        private static readonly uint[] Seed42Seq54 =
        {
            0xa15c02b7u,
            0x7b47f409u,
            0xba1d3330u,
            0x83d2f293u,
            0xbfa4784bu,
            0xcbed606eu,
            0xbfc6a3adu,
            0x812fff6du,
            0xe61f305au,
            0xf9384b90u
        };

        [Test]
        public void NextUInt_Seed42Sequence54_MatchesReferenceVectors()
        {
            var rng = new Pcg32Random(42UL, 54UL);
            for (int i = 0; i < Seed42Seq54.Length; i++)
            {
                Assert.That(rng.NextUInt(), Is.EqualTo(Seed42Seq54[i]), $"index {i}");
            }
        }

        [Test]
        public void State_RoundTrip_RestoresSequence()
        {
            var rng = new Pcg32Random(42UL, 54UL);
            for (int i = 0; i < 3; i++)
            {
                rng.NextUInt();
            }

            RandomState saved = rng.State;
            uint[] expected = new uint[5];
            for (int i = 0; i < expected.Length; i++)
            {
                expected[i] = rng.NextUInt();
            }

            rng.State = saved;
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(rng.NextUInt(), Is.EqualTo(expected[i]), $"restored index {i}");
            }

            var restored = new Pcg32Random(saved);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(restored.NextUInt(), Is.EqualTo(expected[i]), $"ctor index {i}");
            }
        }

        [Test]
        public void NextInt_StaysWithinRange()
        {
            var rng = new Pcg32Random(1UL, 1UL);
            for (int i = 0; i < 256; i++)
            {
                int value = rng.NextInt(3, 10);
                Assert.That(value, Is.GreaterThanOrEqualTo(3).And.LessThan(10));
            }
        }

        [Test]
        public void NextWeighted_RespectsZeroWeights()
        {
            var rng = new Pcg32Random(7UL, 9UL);
            var weights = new[] { 0, 5, 0, 5 };
            for (int i = 0; i < 64; i++)
            {
                int index = rng.NextWeighted(weights);
                Assert.That(index == 1 || index == 3, Is.True);
            }
        }

        [Test]
        public void ManualClock_AdvanceAndSet_UpdateTime()
        {
            var clock = new ManualClock(1_000_000);
            Assert.That(clock.UtcNowUnixSeconds, Is.EqualTo(1_000_000));
            clock.Advance(120);
            Assert.That(clock.UtcNowUnixSeconds, Is.EqualTo(1_000_120));
            clock.Set(900_000);
            Assert.That(clock.UtcNowUnixSeconds, Is.EqualTo(900_000));
        }

        [Test]
        public void SystemClock_ReturnsPositiveUnixTime()
        {
            var clock = new SystemClock();
            Assert.That(clock.UtcNowUnixSeconds, Is.GreaterThan(1_700_000_000L));
        }
    }
}
