using System;
using System.Collections.Generic;
using MergeTales.Core.Diagnostics;

namespace MergeTales.Core.Events
{
    /// <summary>Observes every published event; used for replay tracing.</summary>
    internal interface IEventObserver
    {
        void OnEvent<TEvent>(in TEvent evt)
            where TEvent : struct, IGameEvent;
    }

    /// <summary>
    /// Per-session event bus. Struct events are delivered synchronously in subscription order.
    /// After warm-up (handler lists cached), <see cref="Publish{TEvent}"/> allocates zero bytes.
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, object> _handlers = new Dictionary<Type, object>();

        /// <summary>Optional observer notified before subscribers.</summary>
        internal IEventObserver Observer { get; set; }

        /// <summary>Subscribes <paramref name="handler"/> to events of type <typeparamref name="TEvent"/>.</summary>
        /// <typeparam name="TEvent">Struct event type.</typeparam>
        /// <param name="handler">Handler invoked in subscription order.</param>
        /// <returns>Disposable subscription.</returns>
        public Subscription Subscribe<TEvent>(Action<TEvent> handler)
            where TEvent : struct, IGameEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Type key = typeof(TEvent);
            List<Action<TEvent>> list;
            if (_handlers.TryGetValue(key, out object boxed))
            {
                list = (List<Action<TEvent>>)boxed;
            }
            else
            {
                list = new List<Action<TEvent>>(4);
                _handlers.Add(key, list);
            }

            list.Add(handler);
            return new Subscription(() => Remove(handler));
        }

        /// <summary>Publishes <paramref name="evt"/> to all subscribers of <typeparamref name="TEvent"/>.</summary>
        /// <typeparam name="TEvent">Struct event type.</typeparam>
        /// <param name="evt">Event payload.</param>
        public void Publish<TEvent>(in TEvent evt)
            where TEvent : struct, IGameEvent
        {
            if (Observer != null)
            {
                Observer.OnEvent(in evt);
            }

            if (!_handlers.TryGetValue(typeof(TEvent), out object boxed))
            {
                return;
            }

            List<Action<TEvent>> list = (List<Action<TEvent>>)boxed;
            for (int i = 0; i < list.Count; i++)
            {
                try
                {
                    list[i](evt);
                }
                catch (Exception ex)
                {
                    MergeTalesLog.Error("Events", "Event handler threw; continuing with remaining handlers.", ex);
                }
            }
        }

        /// <summary>Removes all subscriptions.</summary>
        public void Clear()
        {
            _handlers.Clear();
        }

        private void Remove<TEvent>(Action<TEvent> handler)
            where TEvent : struct, IGameEvent
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out object boxed))
            {
                return;
            }

            List<Action<TEvent>> list = (List<Action<TEvent>>)boxed;
            list.Remove(handler);
        }
    }
}
