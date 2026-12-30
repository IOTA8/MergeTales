using System;
using System.Collections.Generic;
using System.Globalization;
using MergeTales.Core.Economy;

namespace MergeTales.Core.Commands
{
    /// <summary>Encodes and decodes <see cref="GrantRewardsCommand"/> replay arguments.</summary>
    internal sealed class GrantRewardsCommandCodec : ICommandCodec<GrantRewardsCommand>
    {
        private const int NullReward = -1;

        public void WriteArgs(in GrantRewardsCommand command, IReplayArgWriter writer)
        {
            int count = command.Rewards != null ? command.Rewards.Count : 0;
            writer.WriteString("source", command.Source);
            writer.WriteInt("count", count);
            for (int i = 0; i < count; i++)
            {
                Reward reward = command.Rewards[i];
                string prefix = Prefix(i);
                writer.WriteInt(prefix + "kind", reward != null ? (int)reward.Kind : NullReward);
                if (reward != null)
                {
                    writer.WriteString(prefix + "id", reward.Id);
                    writer.WriteInt(prefix + "amount", reward.Amount);
                }
            }
        }

        public GrantRewardsCommand ReadArgs(IReplayArgReader reader)
        {
            string source = reader.ReadString("source");
            int count = reader.ReadInt("count");
            if (count < 0)
            {
                throw new FormatException("Negative reward count.");
            }

            // Grow as entries are read so a bogus count fails on the first missing entry.
            var rewards = new List<Reward>();
            for (int i = 0; i < count; i++)
            {
                string prefix = Prefix(i);
                int kind = reader.ReadInt(prefix + "kind");
                rewards.Add(kind == NullReward
                    ? null
                    : new Reward((RewardKind)kind, reader.ReadString(prefix + "id"), reader.ReadInt(prefix + "amount")));
            }

            return new GrantRewardsCommand(source, rewards);
        }

        private static string Prefix(int index) => "r" + index.ToString(CultureInfo.InvariantCulture) + ".";
    }

    /// <summary>Encodes and decodes <see cref="SpendCurrencyCommand"/> replay arguments.</summary>
    internal sealed class SpendCurrencyCommandCodec : ICommandCodec<SpendCurrencyCommand>
    {
        public void WriteArgs(in SpendCurrencyCommand command, IReplayArgWriter writer)
        {
            writer.WriteString("currency", command.CurrencyId);
            writer.WriteInt("amount", command.Amount);
        }

        public SpendCurrencyCommand ReadArgs(IReplayArgReader reader)
        {
            return new SpendCurrencyCommand(reader.ReadString("currency"), reader.ReadLong("amount"));
        }
    }
}
