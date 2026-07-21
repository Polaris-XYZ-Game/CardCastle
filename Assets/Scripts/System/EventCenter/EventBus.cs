using System;
using System.Collections.Generic;

public static class EventBus
{
    // 核心字典：键是事件的“类型”，值是对应的“委托(方法列表)”
    private static readonly Dictionary<Type, Delegate> eventDictionary = new Dictionary<Type, Delegate>();

    public static void Subscribe<T>(Action<T> listener) where T : struct
    {
        Type eventType = typeof(T);

        if (eventDictionary.ContainsKey(eventType))
        {
            eventDictionary[eventType] = Delegate.Combine(eventDictionary[eventType], listener);
        }
        else
        {
            eventDictionary.Add(eventType, listener);
        }
    }

    public static void Unsubscribe<T>(Action<T> listener) where T : struct
    {
        Type eventType = typeof(T);

        if (eventDictionary.ContainsKey(eventType))
        {
            var currentDelegate = eventDictionary[eventType];
            var newDelegate = Delegate.Remove(currentDelegate, listener);

            if (newDelegate == null)
            {
                eventDictionary.Remove(eventType);
            }
            else
            {
                eventDictionary[eventType] = newDelegate;
            }
        }
    }

    public static void Publish<T>(T eventMessage) where T : struct
    {
        Type eventType = typeof(T);

        if (eventDictionary.TryGetValue(eventType, out Delegate existingDelegate))
        {
            if (existingDelegate is Action<T> action)
            {
                action.Invoke(eventMessage);
            }
        }
    }

    public static void ClearAll()
    {
        eventDictionary.Clear();
    }
}