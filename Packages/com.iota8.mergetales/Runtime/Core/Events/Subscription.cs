using System;

namespace MergeTales.Core.Events
{
    /// <summary>Dispose to unsubscribe. Views dispose all subscriptions in OnDisable/OnDestroy.</summary>
    public readonly struct Subscription : IDisposable
    {
        private readonly Action _dispose;

        /// <summary>Creates a subscription that runs <paramref name="dispose"/> once.</summary>
        /// <param name="dispose">Unsubscribe action; may be null.</param>
        internal Subscription(Action dispose)
        {
            _dispose = dispose;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _dispose?.Invoke();
        }
    }
}
