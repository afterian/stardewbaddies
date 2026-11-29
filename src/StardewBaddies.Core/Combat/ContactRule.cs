using StardewBaddies.Core.Bosses;

namespace StardewBaddies.Core.Combat;

/// <summary>
/// When touching a boss's body hurts. Only a boss walking into you does: standing next to it to fight, or being beside
/// it as it winds up, lands, recovers or is staggered, never hurts. Every other hit comes from a marked attack.
/// </summary>
public static class ContactRule
{
    public static bool Hurts(BossState state, bool walking) => state == BossState.Idle && walking;
}
