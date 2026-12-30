namespace MergeTales.Core.Commands
{
    /// <summary>Converts a command to and from replay arguments.</summary>
    /// <typeparam name="TCommand">Command struct type.</typeparam>
    public interface ICommandCodec<TCommand>
        where TCommand : struct, ICommand
    {
        /// <summary>Writes command arguments into a replay entry.</summary>
        /// <param name="command">Command to encode.</param>
        /// <param name="writer">Arg writer.</param>
        void WriteArgs(in TCommand command, IReplayArgWriter writer);

        /// <summary>Reads a command from replay arguments.</summary>
        /// <param name="reader">Arg reader.</param>
        /// <returns>Decoded command.</returns>
        TCommand ReadArgs(IReplayArgReader reader);
    }
}
