using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Events/Signal Channel", fileName = "SignalChannel")]
public sealed class SignalChannel : ScriptableObject
{
    private event Action raised;

    public void Subscribe(Action listener) => raised += listener;
    public void Unsubscribe(Action listener) => raised -= listener;
    public void Raise() => raised?.Invoke();

    private void OnDisable() => raised = null;
}