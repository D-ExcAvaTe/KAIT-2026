using System;
using Unity.Collections;
using UnityEngine;

public static class NativeParallelHashMapExtensions
{
    public static void SafeAdd<TKey, TValue>(this NativeParallelHashMap<TKey, TValue> hashmap, TKey key, TValue value)
        where TKey : unmanaged, IEquatable<TKey> where TValue : unmanaged
    {
        if (!hashmap.TryAdd(key, value))
        {
            Debug.LogError($"Failed to add {key} to {hashmap}");
        }
    }
    
    public static void SafeUpdate<TKey, TValue>(this NativeParallelHashMap<TKey, TValue> hashmap, TKey key, TValue value)
        where TKey : unmanaged, IEquatable<TKey> where TValue : unmanaged
    {
        if (hashmap.ContainsKey(key))
        {
            hashmap[key] = value;
        }
        else
        {
            Debug.LogError($"{key.GetHashCode()}({key}) not found in {hashmap}");
        }
    }
    
    public static TValue SafeRead<TKey, TValue>(this NativeParallelHashMap<TKey, TValue> hashmap, TKey key)
        where TKey : unmanaged, IEquatable<TKey> where TValue : unmanaged
    {
        if (hashmap.TryGetValue(key, out TValue value))
        {
            return value;
        }
        
        Debug.LogError($"{key.GetHashCode()}({key}) not found in {hashmap}");
        return default;
    }
}