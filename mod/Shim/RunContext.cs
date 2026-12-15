using System;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace SpireHost.Driver;

// The members of the host's RunContext / EpisodeCounters that the encoder (HostSrc, unmodified) reads, implemented for
// the real client. Single seat and co-op (1..4 seats): the per-seat GLOBAL fields are filled from the public state the
// client has (room, side, map screen), while the host's private seat bookkeeping (votes / act-ready) degrades to 0.

/// <summary>Public win history (obs O3, GLOBAL 44-48): the host counts CombatManager.CombatWon; see SpireAdvisor.Game.WinHistory.</summary>
public sealed class EpisodeCounters
{
    public long CombatsWon;
    public int ElitesWon;
    public int BossesWon;
    public int LastWonRoomType = -1;
    public int LastWonTotalFloor = -1;
}

public sealed class RunContext
{
    public RunContext(RunState run, EpisodeCounters counters)
    {
        Run = run;
        Counters = counters;
    }

    public RunState Run { get; }

    public RunManager RunManager => RunManager.Instance;

    public EpisodeCounters Counters { get; }

    /// <summary>Public draw-pile position knowledge maintained by read-only Harmony hooks (DrawKnowledgeTracker).</summary>
    public DrawPileKnowledge DrawKnowledge { get; } = new DrawPileKnowledge();

    public bool IntentPerformed(Creature enemy) => SpireAdvisor.Game.IntentTracker.IntentPerformed(enemy);

    /// <summary>
    /// "A use of this potion has been requested and is not executed yet". The real client only knows its own popup's
    /// view (PotionModel.IsQueued); another seat's queued potion is not visible here, so it reads as not queued.
    /// </summary>
    public bool IsPotionQueued(PotionModel potion) => potion.IsQueued;

    /// <summary>
    /// The screen a seat has open, as far as it follows from state every client shares (obs erratum H5, GLOBAL 52-55).
    /// COMBAT while a combat is in progress; MAP for the map room (and for the local seat once its map screen is open);
    /// else the current room's screen. Per-seat votes / act-ready flags are host bookkeeping the client does not keep,
    /// so they read as "no screen" rather than aborting the frame.
    /// </summary>
    public DecisionKind SeatScreen(int seat)
    {
        if (CombatManager.Instance.IsInProgress)
        {
            return DecisionKind.Combat;
        }
        AbstractRoom? room = Run.CurrentRoom;
        if (room is MapRoom)
        {
            return DecisionKind.Map;
        }
        if (seat == SpireAdvisor.Game.LocalSeat.Index(Run) && NMapScreen.Instance?.IsOpen == true)
        {
            return DecisionKind.Map;
        }
        return room switch
        {
            EventRoom => DecisionKind.Event,
            MerchantRoom => DecisionKind.Shop,
            RestSiteRoom => DecisionKind.Rest,
            TreasureRoom => DecisionKind.Treasure,
            _ => DecisionKind.None,
        };
    }

    /// <summary>
    /// PUBLIC per-seat status bits (obs erratum H5, GLOBAL 56-59): "proceeded / act-ready / voted" facts the host records
    /// while it drives every seat. The real client does not keep that per-seat ledger, so it reports 0 (= nothing known)
    /// instead of inventing flags; single-seat frames do not read this at all.
    /// </summary>
    public int SeatStatusBits(int seat) => 0;
}
