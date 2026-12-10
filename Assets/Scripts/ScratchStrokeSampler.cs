using System.Collections.Generic;
using UnityEngine;

internal sealed class ScratchStrokeSampler
{
    private const float MaxStrokeDistance = 2f;

    private struct StrokeState
    {
        public Vector2 LastStamp;
        public Vector3 LocalSlot;
        public int LastSeenFrame;
    }

    private readonly Dictionary<Transform, StrokeState> strokes =
        new Dictionary<Transform, StrokeState>(32);

    public void Record(
        Transform source,
        Vector2 position,
        Vector3 localPosition,
        Vector2 halfBrush,
        float diameter,
        float sampleDistance,
        int frame,
        Rect area,
        ScratchStampBatch batch)
    {
        bool hadState = strokes.TryGetValue(source, out StrokeState state);
        if (hadState && state.LastSeenFrame == frame)
            return;

        bool continuous = hadState &&
                          state.LastSeenFrame == frame - 1 &&
                          state.LocalSlot == localPosition;

        float distanceSquared = (position - state.LastStamp).sqrMagnitude;
        float interval = Mathf.Clamp(diameter * 0.4f, 0.005f, sampleDistance);

        if (!continuous || distanceSquared > MaxStrokeDistance * MaxStrokeDistance)
        {
            batch.Add(area, position, halfBrush);
            state.LastStamp = position;
        }
        else if (distanceSquared >= interval * interval)
        {
            int steps = Mathf.CeilToInt(Mathf.Sqrt(distanceSquared) / interval);
            for (int i = 1; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(state.LastStamp, position, (float)i / steps);
                batch.Add(area, point, halfBrush);
            }

            state.LastStamp = position;
        }

        state.LocalSlot = localPosition;
        state.LastSeenFrame = frame;
        strokes[source] = state;
    }

    public void Clear()
    {
        strokes.Clear();
    }
}