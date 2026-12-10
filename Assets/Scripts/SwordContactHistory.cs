using System.Collections.Generic;
using UnityEngine;

internal sealed class SwordContactHistory
{
    private HashSet<SpriteRenderer> previous = new HashSet<SpriteRenderer>();
    private HashSet<SpriteRenderer> current = new HashSet<SpriteRenderer>();

    public void BeginScan()
    {
        current.Clear();
    }

    public bool Record(SpriteRenderer sword)
    {
        return current.Add(sword) && !previous.Contains(sword);
    }

    public void EndScan()
    {
        var reusable = previous;
        previous = current;
        current = reusable;
    }

    public void Clear()
    {
        previous.Clear();
        current.Clear();
    }
}