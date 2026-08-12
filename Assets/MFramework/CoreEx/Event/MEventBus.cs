using System;
using System.Collections.Generic;

namespace MFramework.Core.Event
{
    public sealed class MEventBus
    {
        private readonly Dictionary<string, List<Action>> _eventHandlers = new();
        private readonly Dictionary<Type, List<Delegate>> _typeEventHandlers = new();

        public bool Register(string eventName, Action handler)
        {
            ValidateEventName(eventName);
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            if (!_eventHandlers.TryGetValue(eventName, out List<Action> handlers))
            {
                handlers = new List<Action>();
                _eventHandlers.Add(eventName, handlers);
            }

            if (handlers.Contains(handler)) return false;

            handlers.Add(handler);
            return true;
        }

        public bool Register<TEvent>(Action<TEvent> handler) where TEvent : IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            Type eventType = typeof(TEvent);
            if (!_typeEventHandlers.TryGetValue(eventType, out List<Delegate> handlers))
            {
                handlers = new List<Delegate>();
                _typeEventHandlers.Add(eventType, handlers);
            }

            if (handlers.Contains(handler)) return false;

            handlers.Add(handler);
            return true;
        }

        public void Publish(string eventName)
        {
            ValidateEventName(eventName);

            if (!_eventHandlers.TryGetValue(eventName, out List<Action> handlers)) return;

            foreach (Action handler in handlers.ToArray())
            {
                handler.Invoke();
            }
        }

        public void Publish<TEvent>(TEvent eventData) where TEvent : IEvent
        {
            if (eventData is null) throw new ArgumentNullException(nameof(eventData));

            Type eventType = typeof(TEvent);
            if (!_typeEventHandlers.TryGetValue(eventType, out List<Delegate> handlers)) return;

            foreach (Delegate handler in handlers.ToArray())
            {
                ((Action<TEvent>)handler).Invoke(eventData);
            }
        }

        public bool Unregister(string eventName, Action handler)
        {
            ValidateEventName(eventName);
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!_eventHandlers.TryGetValue(eventName, out List<Action> handlers)) return false;

            bool removed = handlers.Remove(handler);
            if (handlers.Count == 0)
            {
                _eventHandlers.Remove(eventName);
            }

            return removed;
        }

        public bool Unregister<TEvent>(Action<TEvent> handler) where TEvent : IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            Type eventType = typeof(TEvent);
            if (!_typeEventHandlers.TryGetValue(eventType, out List<Delegate> handlers)) return false;

            bool removed = handlers.Remove(handler);
            if (handlers.Count == 0)
            {
                _typeEventHandlers.Remove(eventType);
            }

            return removed;
        }

        public void Clear()
        {
            _eventHandlers.Clear();
            _typeEventHandlers.Clear();
        }

        public void Clear(string eventName)
        {
            ValidateEventName(eventName);
            _eventHandlers.Remove(eventName);
        }

        public void Clear<TEvent>() where TEvent : IEvent
        {
            _typeEventHandlers.Remove(typeof(TEvent));
        }

        private static void ValidateEventName(string eventName)
        {
            if (string.IsNullOrWhiteSpace(eventName))
            {
                throw new ArgumentException("事件名称不能为空。", nameof(eventName));
            }
        }
    }
}
