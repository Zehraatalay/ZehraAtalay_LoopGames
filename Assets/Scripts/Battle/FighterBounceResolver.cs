using System;
using UnityEngine;

internal sealed class FighterBounceResolver
{
    private readonly Fighter[] fighters;
    private readonly BodyContactTracker contacts;
    private readonly float speed;
    private readonly float duration;
    private readonly Action<Fighter> bounceStarted;

    public FighterBounceResolver(
        Fighter[] fighters,
        float speed,
        float duration,
        Action<Fighter> bounceStarted)
    {
        this.fighters = fighters;
        this.speed = speed;
        this.duration = duration;
        this.bounceStarted = bounceStarted;
        contacts = new BodyContactTracker(fighters);
    }

    public void BeginNewContactBounces(float now)
    {
        for (int i = 0; i < fighters.Length; i++)
        {
            Fighter first = fighters[i];
            if (!first.Alive)
                continue;

            for (int j = i + 1; j < fighters.Length; j++)
            {
                Fighter second = fighters[j];
                if (!second.Alive || !contacts.TryBeginContact(i, j, out Vector2 away))
                    continue;

                StartBounce(first, away, now);
                StartBounce(second, -away, now);
            }
        }
    }

    public bool TryApplyBounce(Fighter fighter, float now)
    {
        if (!fighter.TryGetBounceVelocity(now, duration, speed, out Vector2 velocity))
            return false;

        fighter.Body.linearVelocity = velocity;
        return true;
    }

    private void StartBounce(Fighter fighter, Vector2 direction, float now)
    {
        fighter.BeginBounce(direction, now, duration);
        bounceStarted?.Invoke(fighter);
    }
}