using System;

namespace MergeTales.Core.Commands
{
    /// <summary>Validates and applies one command type inside the session pipeline.</summary>
    internal interface ICommandExecutor<TCommand>
        where TCommand : struct, ICommand
    {
        CommandResult Execute(GameSession session, in TCommand command);
    }

    /// <summary>Type-erased link between a stable command name and its executor and codec.</summary>
    internal abstract class CommandBinding
    {
        protected CommandBinding(string name)
        {
            Name = name;
        }

        public string Name { get; }

        /// <summary>Decodes a recorded command. Returns false when the arguments are malformed.</summary>
        public abstract bool TryDecode(IReplayArgReader reader, out Func<GameSession, CommandResult> run);
    }

    /// <summary>Binds a command type to its executor and replay codec.</summary>
    internal sealed class CommandBinding<TCommand> : CommandBinding
        where TCommand : struct, ICommand
    {
        public CommandBinding(ICommandExecutor<TCommand> executor, ICommandCodec<TCommand> codec)
            : base(default(TCommand).Name)
        {
            Executor = executor ?? throw new ArgumentNullException(nameof(executor));
            Codec = codec ?? throw new ArgumentNullException(nameof(codec));
        }

        public ICommandExecutor<TCommand> Executor { get; }

        public ICommandCodec<TCommand> Codec { get; }

        public override bool TryDecode(IReplayArgReader reader, out Func<GameSession, CommandResult> run)
        {
            TCommand command;
            try
            {
                command = Codec.ReadArgs(reader);
            }
            catch (FormatException)
            {
                run = null;
                return false;
            }

            run = session => session.Execute(in command);
            return true;
        }
    }
}
