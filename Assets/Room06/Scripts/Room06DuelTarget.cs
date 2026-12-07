using System;
using UnityEngine;
using VampireCombatTest;

// The finale's single-opponent contract, backed by a persistent chapter encounter.
public sealed class Room06DuelTarget : MonoBehaviour
{
    public CombatFighter Fighter { get; private set; }
    public Room06Combat Combat { get; private set; }
    public Func<float, bool> ReceivePlayerHit;
    public Action<float> AnticipateMelee;
    public Action<Vector3, Vector3> MistCrossed;
    public Action PlayerDeflected;
    public bool IsAlive => Fighter && Fighter.Alive;
    public bool CombatActive => Combat && Combat.CameraEncounterActive && IsAlive;
    public void Bind(Room06Combat owner, CombatFighter fighter) { Combat = owner; Fighter = fighter; }
    public bool TakeDamage(float damage)
    {
        if (!IsAlive || !CombatActive) return false;
        if (ReceivePlayerHit != null) return ReceivePlayerHit(damage);
        return Fighter.Receive(Combat.Fighter, Combat.ScalePlayerDamage(damage), false, false);
    }
    public void PrepareMeleeGuard(float delay) => AnticipateMelee?.Invoke(delay);
    public void TryBreakBloodLock(Vector3 from, Vector3 to) => MistCrossed?.Invoke(from, to);
    public void DeflectedByPlayer()
    {
        if (PlayerDeflected != null) PlayerDeflected();
        else if (Fighter && Fighter.Alive) { Fighter.Stagger(true); Fighter.ChapterStunUntil = Time.time + .48f; }
    }
}
