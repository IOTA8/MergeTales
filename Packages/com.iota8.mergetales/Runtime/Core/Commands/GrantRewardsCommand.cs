using System;
using System.Collections.Generic;
using MergeTales.Core.Economy;

namespace MergeTales.Core.Commands
{
    /// <summary>Grants a reward bundle from an external source, such as a gift or a purchase.</summary>
    public readonly struct GrantRewardsCommand : ICommand
    {
        /// <summary>Stable source id for analytics and replay.</summary>
        public readonly string Source;

        /// <summary>Rewards granted together or not at all.</summary>
        public readonly IReadOnlyList<Reward> Rewards;

        /// <inheritdoc />
        public string Name => "grant_rewards";

        /// <summary>Creates a grant-rewards command.</summary>
        /// <param name="source">Stable source id; null becomes empty.</param>
        /// <param name="rewards">Rewards to grant; an empty bundle is rejected.</param>
        public GrantRewardsCommand(string source, IReadOnlyList<Reward> rewards)
        {
            Source = source ?? string.Empty;
            Rewards = rewards ?? Array.Empty<Reward>();
        }
    }
}
