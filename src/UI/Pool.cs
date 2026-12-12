using System;
using System.Collections.Generic;

namespace SaS2Explorer.UI;

/// <summary>
/// Simple object pool, mirroring UniverseLib.UI.ObjectPool.Pool.
/// </summary>
public static class Pool
{
    private static readonly Dictionary<Type, Queue<object>> _pools = [];

    public static T Borrow<T>() where T : class, new()
    {
        if (_pools.TryGetValue(typeof(T), out var queue) && queue.Count > 0)
            return (T)queue.Dequeue();
        return new T();
    }

    public static object Borrow(Type type)
    {
        if (_pools.TryGetValue(type, out var queue) && queue.Count > 0)
            return queue.Dequeue();
        return Activator.CreateInstance(type);
    }

    public static void Return<T>(T instance) where T : class
    {
        if (instance == null) return;
        if (!_pools.TryGetValue(typeof(T), out var queue))
        {
            queue = new Queue<object>();
            _pools[typeof(T)] = queue;
        }
        queue.Enqueue(instance);
    }

    public static void Return(Type type, object instance)
    {
        if (instance == null) return;
        if (!_pools.TryGetValue(type, out var queue))
        {
            queue = new Queue<object>();
            _pools[type] = queue;
        }
        queue.Enqueue(instance);
    }
}

/// <summary>Interface for objects that can be pooled and re-initialized.</summary>
public interface IPooledObject
{
    void OnBorrowedFromPool(object owner);
    void OnReturnToPool();
}
