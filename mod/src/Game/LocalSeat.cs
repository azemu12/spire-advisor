using System;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

namespace SpireAdvisor.Game;

/// <summary>
/// Who "we" are in a run. A co-op run has 1..4 seats and the local game instance only acts for its own seat:
/// <see cref="LocalContext.NetId"/> is that player's NetId (RunManager.Launch binds it), and the seat index is the
/// player's index in <see cref="RunState.Players"/> (the encoder's seat id). In a single-seat run this is seat 0.
/// </summary>
public static class LocalSeat
{
    /// <summary>The local player, or null while no run is set up yet (and, for a multi-seat run, no local seat is known).</summary>
    public static Player? Me(RunState? run)
    {
        if (run == null || run.Players.Count == 0)
        {
            return null;
        }
        try
        {
            Player? me = LocalContext.GetMe(run);
            if (me != null)
            {
                return me;
            }
        }
        catch
        {
            // LocalContext throws while a run is being torn down (no net id bound): fall through.
        }
        // Fallback for engine states where LocalContext has no NetId (single-seat runs, transient setup).
        return run.Players.Count == 1 ? run.Players[0] : null;
    }

    /// <summary>The local seat index in <see cref="RunState.Players"/>, or -1 when it cannot be resolved.</summary>
    public static int Index(RunState? run)
    {
        if (run == null)
        {
            return -1;
        }
        Player? me = Me(run);
        if (me == null)
        {
            return -1;
        }
        try
        {
            int seat = run.GetPlayerSlotIndex(me);
            return seat >= 0 && seat < run.Players.Count ? seat : -1;
        }
        catch
        {
            return run.Players.Count == 1 && ReferenceEquals(run.Players[0], me) ? 0 : -1;
        }
    }

    /// <summary>True when the run has more than one seat (co-op).</summary>
    public static bool IsCoop(RunState? run) => run != null && run.Players.Count > 1;
}
