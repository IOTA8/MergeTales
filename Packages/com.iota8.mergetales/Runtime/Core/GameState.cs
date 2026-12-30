using MergeTales.Core.Board;
using MergeTales.Core.Random;

namespace MergeTales.Core
{
    /// <summary>
    /// Mutable runtime state for a session (saved). Board plus replay/save counters;
    /// energy, wallet, orders and other slices land in later PRs.
    /// </summary>
    public sealed class GameState
    {
        /// <summary>Board cells and live item instances.</summary>
        public BoardState Board { get; }

        /// <summary>PCG32 state snapshot (kept in sync with the session <see cref="IRandom"/>).</summary>
        public RandomState Random { get; internal set; }

        /// <summary>Next instance id that will be allocated (forwarded from the board).</summary>
        public int NextInstanceId => Board.NextInstanceId;

        /// <summary>Last wall-clock Unix seconds observed by <see cref="GameSession.Tick"/>.</summary>
        public long LastSeenUnixSeconds { get; internal set; }

        /// <summary>Increments once per successful command.</summary>
        public long CommandCounter { get; internal set; }

        /// <summary>
        /// Creates a game state wrapping an existing board.
        /// </summary>
        /// <param name="board">Board state; must not be null.</param>
        /// <param name="random">Optional initial PRNG snapshot.</param>
        /// <param name="lastSeenUnixSeconds">Initial last-seen clock value.</param>
        /// <param name="commandCounter">Initial successful-command count.</param>
        public GameState(
            BoardState board,
            RandomState random = default,
            long lastSeenUnixSeconds = 0,
            long commandCounter = 0)
        {
            Board = board ?? throw new System.ArgumentNullException(nameof(board));
            Random = random;
            LastSeenUnixSeconds = lastSeenUnixSeconds;
            CommandCounter = commandCounter;
        }

        /// <summary>Creates a new empty board game state.</summary>
        /// <param name="width">Board width.</param>
        /// <param name="height">Board height.</param>
        /// <returns>New game state.</returns>
        public static GameState NewEmptyBoard(int width = 7, int height = 9)
        {
            return new GameState(new BoardState(width, height));
        }

        /// <summary>Deep-copies board and counters for undo snapshots and replay setup.</summary>
        /// <returns>Independent clone.</returns>
        public GameState Clone()
        {
            return new GameState(
                Board.Clone(),
                Random,
                LastSeenUnixSeconds,
                CommandCounter);
        }
    }
}
