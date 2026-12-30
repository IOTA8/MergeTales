using MergeTales.Core.Board;

namespace MergeTales.Core
{
    /// <summary>
    /// Mutable runtime state for a session (saved). Skeleton holds the board;
    /// energy, wallet, orders and other slices land in later PRs.
    /// </summary>
    public sealed class GameState
    {
        /// <summary>Board cells and live item instances.</summary>
        public BoardState Board { get; }

        /// <summary>
        /// Creates a game state wrapping an existing board.
        /// </summary>
        /// <param name="board">Board state; must not be null.</param>
        public GameState(BoardState board)
        {
            Board = board ?? throw new System.ArgumentNullException(nameof(board));
        }

        /// <summary>Creates a new empty board game state.</summary>
        /// <param name="width">Board width.</param>
        /// <param name="height">Board height.</param>
        /// <returns>New game state.</returns>
        public static GameState NewEmptyBoard(int width = 7, int height = 9)
        {
            return new GameState(new BoardState(width, height));
        }
    }
}
