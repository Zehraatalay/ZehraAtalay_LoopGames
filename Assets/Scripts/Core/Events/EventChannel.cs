using System;
using UnityEngine;

public abstract class EventChannel<T> : ScriptableObject
{
    private event Action<T> raised;

    public void Subscribe(Action<T> listener) => raised += listener;
    public void Unsubscribe(Action<T> listener) => raised -= listener;
    public void Raise(T value) => raised?.Invoke(value);

    private void OnDisable() => raised = null;
}