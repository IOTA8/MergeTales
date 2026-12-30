using MergeTales.Core.Board;
using MergeTales.Core.Energy;

namespace MergeTales.Core
{
    /// <summary>
    /// Mutable runtime state for a session (saved). Holds the board and energy;
    /// wallet, orders and other slices land in later PRs.
    /// </summary>
    public sealed class GameState
    {
        /// <summary>Board cells and live item instances.</summary>
        public BoardState Board { get; }

        /// <summary>Energy amount and regeneration anchor (plain data for later serialization).</summary>
        public EnergyState Energy { get; }

        /// <summary>
        /// Creates a game state wrapping an existing board and optional energy.
        /// When <paramref name="energy"/> is null, starts at 0 energy with anchor 0.
        /// </summary>
        /// <param name="board">Board state; must not be null.</param>
        /// <param name="energy">Energy state; a new empty state is created when null.</param>
        public GameState(BoardState board, EnergyState energy = null)
        {
            Board = board ?? throw new System.ArgumentNullException(nameof(board));
            Energy = energy ?? new EnergyState(0, 0);
        }

        /// <summary>Creates a new empty board game state.</summary>
        /// <param name="width">Board width.</param>
        /// <param name="height">Board height.</param>
        /// <param name="energy">Optional initial energy; defaults to 0.</param>
        /// <param name="lastRegenUnixSeconds">Optional regen anchor.</param>
        /// <returns>New game state.</returns>
        public static GameState NewEmptyBoard(
            int width = 7,
            int height = 9,
            int energy = 0,
            long lastRegenUnixSeconds = 0)
        {
            return new GameState(
                new BoardState(width, height),
                new EnergyState(energy, lastRegenUnixSeconds));
        }
    }
}
