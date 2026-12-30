namespace MergeTales.Core.Commands
{
    /// <summary>Encodes and decodes <see cref="DropCommand"/> replay arguments.</summary>
    public sealed class DropCommandCodec : ICommandCodec<DropCommand>
    {
        /// <inheritdoc />
        public void WriteArgs(in DropCommand command, IReplayArgWriter writer)
        {
            writer.WriteCell("from", command.From);
            writer.WriteCell("to", command.To);
        }

        /// <inheritdoc />
        public DropCommand ReadArgs(IReplayArgReader reader)
        {
            return new DropCommand(reader.ReadCell("from"), reader.ReadCell("to"));
        }
    }
}
