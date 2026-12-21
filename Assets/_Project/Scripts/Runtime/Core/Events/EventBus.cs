using System;
using UnityEngine;

namespace Arena.Core.Events
{
    /// <summary>
    /// Marker interface for event payloads. Use small readonly structs to avoid allocations.
    /// </summary>
    public interface IGameEvent
    {
    }

    /// <summary>
    /// Type-safe, decoupled publish/subscribe channel for game-wide events
    /// (for example: participant eliminated, match phase changed, zone shrinking).
    /// Subscribers must unsubscribe in OnDisable/OnDestroy.
    /// </summary>
    public static class EventBus<T> where T : struct, IGameEvent
    {
        private static event Action<T> Handlers;

        public static void Subscribe(Action<T> handler)
        {
            Handlers += handler;
        }

        public static void Unsubscribe(Action<T> handler)
        {
            Handlers -= handler;
        }

        public static void Raise(in T gameEvent)
        {
            Action<T> handlers = Handlers;
            if (handlers == null)
            {
                return;
            }

            // Isolate subscribers so one faulty listener cannot break the others.
            foreach (Delegate handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<T>)handler).Invoke(gameEvent);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        /// <summary>Removes all subscribers of this event type.</summary>
        public static void Clear()
        {
            Handlers = null;
        }
    }
}
