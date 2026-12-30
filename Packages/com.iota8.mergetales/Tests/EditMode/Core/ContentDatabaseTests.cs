using MergeTales.Core.Board;
using MergeTales.Core.Chains;
using NUnit.Framework;

namespace MergeTales.Tests.Core
{
    public sealed class ContentDatabaseTests
    {
        [Test]
        public void ContentId_IsValid_AcceptsSnakeCaseAndRejectsInvalid()
        {
            Assert.That(ContentId.IsValid("item_a_01"), Is.True);
            Assert.That(ContentId.IsValid("a"), Is.True);
            Assert.That(ContentId.IsValid("Item_A"), Is.False);
            Assert.That(ContentId.IsValid(""), Is.False);
            Assert.That(ContentId.IsValid(null), Is.False);
            Assert.That(ContentId.IsValid("bad-id"), Is.False);
        }

        [Test]
        public void CellCoord_IndexRoundTrip_PreservesCoordinates()
        {
            var coord = new CellCoord(3, 5);
            int index = coord.ToIndex(7);
            CellCoord restored = CellCoord.FromIndex(index, 7);
            Assert.That(restored, Is.EqualTo(coord));
            Assert.That(index, Is.EqualTo(38));
        }

        [Test]
        public void TryGetItem_ReturnsDefinitionByStableId()
        {
            ContentDatabase db = BuildSampleDatabase();

            Assert.That(db.TryGetItem("item_a_02", out ItemDefinition item), Is.True);
            Assert.That(item.Id, Is.EqualTo("item_a_02"));
            Assert.That(item.ChainId, Is.EqualTo("chain_a"));
            Assert.That(item.Tier, Is.EqualTo(2));
            Assert.That(db.TryGetItem("missing", out _), Is.False);
        }

        [Test]
        public void TryGetNextTier_ReturnsNextAndFailsAtMaxTier()
        {
            ContentDatabase db = BuildSampleDatabase();

            Assert.That(db.TryGetNextTier("item_a_01", out string next), Is.True);
            Assert.That(next, Is.EqualTo("item_a_02"));

            Assert.That(db.TryGetNextTier("item_a_02", out next), Is.True);
            Assert.That(next, Is.EqualTo("item_a_03"));

            Assert.That(db.TryGetNextTier("item_a_03", out next), Is.False);
            Assert.That(next, Is.Null);
        }

        [Test]
        public void MaxTierItem_HasMaxTierFlag()
        {
            ContentDatabase db = BuildSampleDatabase();

            Assert.That(db.TryGetItem("item_a_03", out ItemDefinition max), Is.True);
            Assert.That((max.Flags & ItemFlags.MaxTier) != 0, Is.True);

            Assert.That(db.TryGetItem("item_a_01", out ItemDefinition first), Is.True);
            Assert.That((first.Flags & ItemFlags.MaxTier) == 0, Is.True);
        }

        [Test]
        public void Constructor_DuplicateItemId_Throws()
        {
            var items = new[]
            {
                MakeItem("item_a_01", "chain_a", 1),
                MakeItem("item_a_01", "chain_a", 1)
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "chain.a", new[] { "item_a_01" })
            };

            Assert.That(
                () => new ContentDatabase(items, chains),
                Throws.ArgumentException.With.Message.Contains("Duplicate item id"));
        }

        [Test]
        public void Constructor_DuplicateChainId_Throws()
        {
            var items = new[]
            {
                MakeItem("item_a_01", "chain_a", 1),
                MakeItem("item_b_01", "chain_b", 1)
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "chain.a", new[] { "item_a_01" }),
                new MergeChain("chain_a", "chain.a", new[] { "item_b_01" })
            };

            Assert.That(
                () => new ContentDatabase(items, chains),
                Throws.ArgumentException.With.Message.Contains("Duplicate chain id"));
        }

        [Test]
        public void MergeChain_TryGetNextTier_MatchesDatabase()
        {
            ContentDatabase db = BuildSampleDatabase();
            Assert.That(db.TryGetChain("chain_a", out MergeChain chain), Is.True);
            Assert.That(chain.MaxTier, Is.EqualTo(3));
            Assert.That(chain.TryGetNextTier("item_a_01", out string next), Is.True);
            Assert.That(next, Is.EqualTo("item_a_02"));
            Assert.That(chain.TryGetNextTier("item_a_03", out _), Is.False);
        }

        private static ContentDatabase BuildSampleDatabase()
        {
            var items = new[]
            {
                MakeItem("item_a_01", "chain_a", 1),
                MakeItem("item_a_02", "chain_a", 2),
                MakeItem("item_a_03", "chain_a", 3)
            };
            var chains = new[]
            {
                new MergeChain("chain_a", "chain.a", new[] { "item_a_01", "item_a_02", "item_a_03" })
            };
            return new ContentDatabase(items, chains);
        }

        private static ItemDefinition MakeItem(string id, string chainId, int tier)
        {
            return new ItemDefinition(
                id,
                chainId,
                tier,
                $"item.{id}.name",
                id,
                sellValue: tier,
                flags: ItemFlags.None);
        }
    }
}
