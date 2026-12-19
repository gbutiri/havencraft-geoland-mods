// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// MineKeeper: finds the mines of the loaded world and keeps a rock, or a copper ore,
// standing in each.
//
// A mine is a Tree Stake that stands on a Miner Zone. Each mine is of a kind: stone, which
// every mine is until the player switches it, or copper. For each mine this class looks at
// what the stake holds. If it holds anything, a rock or an ore or a sapling or a tree, the
// stake is left alone. If it holds nothing, the wait for its kind starts; when the wait is
// over one of the game's rocks (stone) or copper ore objects (copper) is placed in the
// stake and handed to it. When that has been mined out the stake holds nothing again, and
// the wait starts again. The player can switch a mine's kind (Switch below). A switch
// removes the rock or ore standing in the mine, and the wait for the new kind starts then.
//
// How it relates to the game (read in the game's code and data; of it, seen in play in the
// released game, Alpha 7.0.6, with version 0.2.0: a stake on a Miner Zone getting its rock
// after the wait, villagers mining in the mines, the wait starting again after a
// stone or copper rock was mined out, a switch taking a standing copper rock away, and each mine
// still of its kind after a save and a load):
//  - The plot module's tracker files every Tree Stake under the plot it stands on, and
//    hands out that list per plot. So the stakes are found by asking for each Miner
//    Zone's list; the world's objects are never searched. In a multiplayer game the
//    tracker gives a guest no lists, so the plugin only acts for the host.
//  - A Tree Stake is a field. A field remembers the one object that grows in it, and
//    answers with nothing once that object no longer exists. The game uses this for a
//    sapling and then for the tree it becomes. The plugin hands the stake a rock the
//    same way, through the same public call, so "what the stake holds" is the game's
//    own answer and the plugin keeps no list of rocks.
//  - That link is written to the save by the game itself. After loading, a stake with a
//    rock in it still answers with its rock. Only the wait is not saved: a stake found
//    empty after loading waits the whole time again.
//  - The rock is placed with the world object module's own spawn call, where the game
//    would place the stake's sapling. A rock placed that way is an ordinary rock: the
//    game files it under the Miner Zone and offers it to that plot's "Mine Rocks" order
//    without being asked. Copper ore is placed the same way, and the Miner Zone offers it
//    to its "Mine Copper" order. Seen in the released game: villagers
//    mining in the mines, and both kinds mined out; who mined which is not known.
//  - A Miner Zone has no "Plant Trees at Stakes" order, so no villager sows a mine. The
//    player can still sow any empty stake by hand. A stake holding a sapling or a tree
//    is one that holds something, so the plugin waits until it is gone.
//  - The stake's own definition blocks its middle cell for walking. So for the default
//    rock, one cell in size, nobody should be standing where it appears. A stake covers
//    three by three cells in the game's data, so a larger rock or ore lies inside its
//    footprint; where exactly it stands is worked out in CopperChoice. Of the larger
//    ones only the default copper ore has been seen in the game.
//  - Removing what stands in a mine on a switch is done with the world object module's
//    own destroy call. Read in the game's code: destroying drops nothing, the stake then
//    answers with nothing, and a villager working on it drops the job at the next step.
//    The mine's kind is kept in the save (MineSavePart); the stakes are told apart by
//    their object ids, which the game's own save of the stake's link also uses.
//
// The look of a mine (released in Geoland.Mines 0.2.1; seen in the game by the author on HavenCraft Alpha 7.0.6, 2026-12-18). A mine
// is a hole with a ring of small rocks around it, made by MineLook on the clone of the
// stake's model that belongs to that one stake; nothing is saved, and without the plugin
// every stake looks plain again. A stake's model is made late and by distance, so the look
// is applied when the game says the model is loaded (onWorldObjectRepresentationLoaded),
// when the plugin first records the stake as a mine, and when its kind is switched (the ring
// is copper ore for a copper mine). When a stake stops being a mine the look is taken away.
using System;
using System.Collections.Generic;
using Geoland.Shared;
using Unity.Mathematics;
using UnityEngine;

namespace Geoland.Mines;

internal sealed class MineKeeper
{
    /// <summary>The wait unless the settings say otherwise: a berry bush's refill time in the game's data.</summary>
    internal const int DefaultWaitTicks = 21000;

    /// <summary>The shortest wait the plugin accepts: one second of play.</summary>
    internal const int ShortestWaitTicks = 100;

    // The Tree Stake's internal name. The game files stakes on a plot under the same word.
    private const string StakeName = "fieldTree";

    // The stone rock whose small copies ring a stone mine's hole (the smallest of the game's rocks).
    private const string RingStone = "rockE";

    /// <summary>What the plugin remembers about one mine while the world is loaded.</summary>
    internal sealed class Mine
    {
        public WorldObject Stake;
        public ushort PlotId;
        public int3 Position;
        public MineKind Kind;
        public bool HeldSomething;
        public bool HeldRock;
        public bool Failed;
        public long RockDueTick;
    }

    private readonly PlotModule plots;
    private readonly WorldObjectModule worldObjects;
    private readonly SimulationModule simulation;
    private readonly string[] rocks;
    private readonly System.Random dice = new System.Random();
    private readonly int waitTicks;
    private readonly string copperName;
    private readonly int copperWaitTicks;

    private readonly Dictionary<uint, Mine> mineByStakeId = new Dictionary<uint, Mine>();

    // The mines the save said are not stone, by stake id, until each stake has been found
    // (or, after the first look at every mine, has been given up as gone).
    private readonly Dictionary<uint, long[]> savedKinds = new Dictionary<uint, long[]>();
    private bool firstLookDone;
    private volatile bool hasKindsToSave;

    // Each is written once for a world, so that the log shows the look at work without a line per stake.
    private bool lookLogged;
    private bool partMissingLogged;
    private bool lookFailedLogged;

    // Reused on every look, so that looking costs no memory.
    private readonly List<(WorldObject stake, ushort plotId)> stakesOnMinerZones = new List<(WorldObject, ushort)>();
    private readonly HashSet<uint> stakeIdsSeen = new HashSet<uint>();
    private readonly List<uint> stakeIdsToForget = new List<uint>();

    /// <param name="copperName">The copper ore a copper mine gets, or null if this game has none the plugin can place.</param>
    /// <param name="savedMines">The mines the save said are not stone (see MineSaveData); may be empty.</param>
    internal MineKeeper(PlotModule plots, WorldObjectModule worldObjects, SimulationModule simulation, string[] rocks, int waitTicks,
        string copperName, int copperWaitTicks, List<long[]> savedMines)
    {
        this.plots = plots;
        this.worldObjects = worldObjects;
        this.simulation = simulation;
        this.rocks = rocks;
        this.waitTicks = waitTicks;
        this.copperName = copperName;
        this.copperWaitTicks = copperWaitTicks;
        foreach (long[] saved in savedMines)
        {
            savedKinds[(uint)saved[0]] = saved;
        }
        UpdateHasKindsToSave();
    }

    /// <summary>Starts listening for stake models being loaded, to give a mine's stake its look.</summary>
    internal void Subscribe()
    {
        worldObjects.events.onWorldObjectRepresentationLoaded += OnModelLoaded;
    }

    /// <summary>Stops listening. Called when the world ends.</summary>
    internal void Unsubscribe()
    {
        worldObjects.events.onWorldObjectRepresentationLoaded -= OnModelLoaded;
    }

    // The game has just made the model of a world object. If that is a mine's stake, it gets the look.
    private void OnModelLoaded(WOIndex woIndex, WorldObjectDescription description, string variation)
    {
        if (description.worldObjectName != StakeName) return;
        try
        {
            var stake = new WorldObject(woIndex, worldObjects);
            if (!mineByStakeId.ContainsKey((uint)stake.GetID())) return;
            SetLook(stake, true);
        }
        catch (Exception e)
        {
            // The game's event must not be stopped by the look.
            GameHook.Log.LogError("The look of a mine could not be applied: " + e);
        }
    }

    // Gives a stake's model the look of a mine (MineLook), or takes it away. Nothing happens
    // if the model has not been made yet; the event above brings it later.
    private void SetLook(WorldObject stake, bool isMine)
    {
        // The look must never stop a mine's real work.
        try { SetLookUnguarded(stake, isMine); }
        catch (Exception e)
        {
            if (lookFailedLogged) return;
            lookFailedLogged = true;
            GameHook.Log.LogError("The look of a mine could not be applied: " + e);
        }
    }

    private void SetLookUnguarded(WorldObject stake, bool isMine)
    {
        GameObject model = stake.TryGetRepresentation()?.TryGetRepresentation();
        if (model == null) return;
        if (!isMine)
        {
            MineLook.Remove(model, true);
            return;
        }
        uint stakeId = (uint)stake.GetID();
        mineByStakeId.TryGetValue(stakeId, out Mine mine);
        bool copper = mine != null && mine.Kind == MineKind.Copper && copperName != null;
        // The ring: small copies of the copper ore for a copper mine, of the smallest stone rock for a stone mine.
        WorldObjectDescription ringRock = copper ? worldObjects.TryGetDescription(copperName)
            : (worldObjects.TryGetDescription(RingStone) ?? worldObjects.TryGetDescription(rocks[0]));
        float scale = copper ? 0.35f : 0.55f;
        if (!MineLook.Apply(model, ringRock, scale, (int)stakeId))
        {
            if (!partMissingLogged)
            {
                partMissingLogged = true;
                GameHook.Log.LogWarning("The Tree Stake's model has no part named sm_fieldTree; mines keep the plain look.");
            }
            return;
        }
        if (!lookLogged)
        {
            lookLogged = true;
            GameHook.Log.LogInfo("Mine look applied to stake " + stakeId + " (" + (copper ? "copper" : "stone") + ")");
        }
    }
    // Written whenever a mine's kind, or the list of saved kinds, may have changed.
    private void UpdateHasKindsToSave()
    {
        bool any = savedKinds.Count > 0;
        foreach (Mine mine in mineByStakeId.Values)
        {
            if (mine.Kind != MineKind.Stone) any = true;
        }
        hasKindsToSave = any;
    }

    /// <summary>True once every mine has been looked at once, so that "no mine here" can be believed.</summary>
    internal bool LookedAtOnce { get { return firstLookDone; } }

    /// <summary>True when a mine can be switched to copper: the game has an ore the plugin can place.</summary>
    internal bool CopperAvailable { get { return copperName != null; } }

    /// <summary>
    /// True when the save file has anything to list: a mine that is not stone, or one the
    /// save named that has not been found again yet. When false the save holds no file of
    /// the plugin's at all. Kept up to date on the main thread; the game may ask from another.
    /// </summary>
    internal bool HasKindsToSave { get { return hasKindsToSave; } }

    /// <summary>
    /// The mines that are not stone, as the save file lists them. Mines the save named that
    /// have not been found again yet are included, so that a save made at once after loading
    /// loses none.
    /// </summary>
    internal MineSaveData ToSaveData()
    {
        var data = new MineSaveData();
        // The key is the stake's id; the stake itself may be gone by now and cannot be asked.
        foreach (KeyValuePair<uint, Mine> entry in mineByStakeId)
        {
            Mine mine = entry.Value;
            if (mine.Kind == MineKind.Stone) continue;
            data.mines.Add(new long[] { entry.Key, mine.Position.x, mine.Position.y, mine.Position.z, (long)mine.Kind });
        }
        foreach (long[] saved in savedKinds.Values) data.mines.Add(saved);
        return data;
    }

    /// <summary>
    /// The mine that this aimed-at object belongs to: a Tree Stake the plugin has found on
    /// a Miner Zone, or the rock or ore that such a stake holds. False if it is neither.
    /// </summary>
    internal bool TryFindMine(WorldObject aimed, out Mine mine)
    {
        mine = null;
        if (!aimed.IsValid()) return false;

        if (IsStake(aimed))
        {
            return mineByStakeId.TryGetValue((uint)aimed.GetID(), out mine);
        }
        if (!IsMineral(aimed)) return false;

        foreach (Mine candidate in mineByStakeId.Values)
        {
            if (!candidate.Stake.IsValid()) continue;
            FieldWOComponent field = candidate.Stake.TryGetComponent<FieldWOComponent>();
            if (field == null) continue;
            WorldObject held = field.GetPlantObject();
            if (held.IsValid() && held.Equals(aimed))
            {
                mine = candidate;
                return true;
            }
        }
        return false;
    }

    /// <summary>True for a Tree Stake, whatever plot it stands on.</summary>
    internal static bool IsStake(WorldObject worldObject)
    {
        return worldObject.IsValid() && worldObject.description.worldObjectName == StakeName;
    }

    /// <summary>
    /// Switches a mine between stone and copper. A rock or ore standing in it is removed at
    /// once, dropping nothing, and the wait for the new kind starts from zero. Something
    /// else the stake holds, a sapling or a tree sown by hand, is left alone. Returns what
    /// to tell the player.
    /// </summary>
    internal string Switch(Mine mine)
    {
        MineKind to = mine.Kind == MineKind.Stone ? MineKind.Copper : MineKind.Stone;
        if (to == MineKind.Copper && copperName == null)
        {
            return "This version of the game has no copper ore that Geoland Mines can place. This mine stays stone.";
        }
        FieldWOComponent field = mine.Stake.IsValid() ? mine.Stake.TryGetComponent<FieldWOComponent>() : null;
        if (field == null) return "That mine is gone.";

        bool removed = false;
        WorldObject held = field.GetPlantObject();
        if (held.IsValid() && !IsMineral(held))
        {
            // A sapling or a tree: the stake keeps it, and the new kind applies once it is gone.
            mine.Kind = to;
            UpdateHasKindsToSave();
            SetLook(mine.Stake, true);
            GameHook.Log.LogInfo(Describe(mine) + ": switched to " + KindName(to) + "; it holds "
                + held.description.worldObjectName + ", which stays");
            return "This is now a " + KindName(to) + " mine. "
                + "It holds something you sowed; that stays, and the new kind starts once it is gone.";
        }
        string removedName = null;
        if (held.IsValid())
        {
            // The name is taken first: the game's getter asserts on an object that is gone.
            removedName = held.description.worldObjectName;
            worldObjects.DestroyWorldObject(held);
            removed = true;
        }

        mine.Kind = to;
        mine.HeldSomething = false;
        mine.HeldRock = false;
        mine.RockDueTick = simulation.GetTick() + WaitFor(to);
        UpdateHasKindsToSave();
        SetLook(mine.Stake, true);
        GameHook.Log.LogInfo(Describe(mine) + ": switched to " + KindName(to)
            + (removed ? ", took away " + removedName : "") + "; the first one comes in " + WaitFor(to) + " ticks");
        return "This is now a " + KindName(to) + " mine." + (removed ? " What stood in it was taken away." : "")
            + " " + (to == MineKind.Copper ? "Copper ore" : "A rock") + " appears after the wait.";
    }

    /// <summary>True when the loaded world has at least one Miner Zone.</summary>
    internal bool AnyMinerZone()
    {
        foreach (PlotInfo plot in plots.GetAllPlotInfos())
        {
            if (IsMinerZone(plot)) return true;
        }
        return false;
    }

    /// <summary>
    /// Looks at every mine once: notes what each holds, starts or continues its wait, and
    /// places a rock where the wait is over. Called about once a second.
    /// </summary>
    internal void LookAtMines()
    {
        // The stakes are collected first and acted on afterwards, so that placing a rock
        // never changes a list of the game's while it is being read.
        stakesOnMinerZones.Clear();
        foreach (PlotInfo plot in plots.GetAllPlotInfos())
        {
            if (!IsMinerZone(plot)) continue;
            foreach (WorldObject stake in plots.tracker.GetWorldObjects(plot.id, StakeName))
            {
                if (stake.IsValid() && stake.description.worldObjectName == StakeName)
                {
                    stakesOnMinerZones.Add((stake, plot.id));
                }
            }
        }

        stakeIdsSeen.Clear();
        if (stakesOnMinerZones.Count > 0)
        {
            long now = simulation.GetTick();
            foreach ((WorldObject stake, ushort plotId) in stakesOnMinerZones)
            {
                FieldWOComponent field = stake.TryGetComponent<FieldWOComponent>();
                if (field == null) continue;

                uint stakeId = (uint)stake.GetID();
                stakeIdsSeen.Add(stakeId);
                try
                {
                    LookAtMine(stake, stakeId, field, plotId, now);
                }
                catch (Exception e)
                {
                    // One mine that cannot be kept must not stop the others. It is left
                    // alone for the rest of this world's session, and the log says why.
                    if (mineByStakeId.TryGetValue(stakeId, out Mine failed)) failed.Failed = true;
                    GameHook.Log.LogError("The mine with stake " + stakeId + " on plot " + plotId + " is left alone after an error: " + e);
                }
            }
        }
        ForgetMinesNotSeen();

        // Every stake on a Miner Zone has been looked at once now. What the save listed
        // that was not found is a stake that is gone, or no longer a mine: dropped quietly.
        if (!firstLookDone)
        {
            firstLookDone = true;
            if (copperName != null) savedKinds.Clear();
        }
        UpdateHasKindsToSave();
    }

    private void LookAtMine(WorldObject stake, uint stakeId, FieldWOComponent field, ushort plotId, long now)
    {
        bool firstLook = !mineByStakeId.TryGetValue(stakeId, out Mine mine);
        if (firstLook)
        {
            mine = new Mine();
            mine.Position = stake.GetTransform().pos;
            mineByStakeId[stakeId] = mine;
            TakeKindFromSave(mine, stakeId);
            SetLook(stake, true);
        }
        mine.Stake = stake;
        mine.PlotId = plotId;
        if (mine.Failed) return;

        int wait = WaitFor(mine.Kind);
        string what = mine.Kind == MineKind.Copper ? "ore" : "rock";
        WorldObject held = field.GetPlantObject();
        if (held.IsValid())
        {
            mine.HeldSomething = true;
            mine.HeldRock = IsMineral(held);
            if (firstLook)
            {
                GameHook.Log.LogInfo(Describe(mine) + " holds " + held.description.worldObjectName + " already");
            }
            return;
        }

        if (mine.HeldSomething)
        {
            GameHook.Log.LogInfo(Describe(mine) + ": " + (mine.HeldRock ? "its " + what + " is gone" : "what it held is gone")
                + "; the next " + what + " comes in " + wait + " ticks");
            mine.HeldSomething = false;
            mine.HeldRock = false;
            mine.RockDueTick = now + wait;
            return;
        }

        if (firstLook)
        {
            GameHook.Log.LogInfo(Describe(mine) + " is empty; its first " + what + " comes in " + wait + " ticks");
            mine.RockDueTick = now + wait;
            return;
        }

        if (now >= mine.RockDueTick) PlaceRock(stake, field, mine);
    }

    // A stake the save listed as a mine of another kind than stone gets that kind back,
    // if it is still at the same place. Without a copper ore to place (a changed game) the
    // list is left as it is, so that it is written back.
    private void TakeKindFromSave(Mine mine, uint stakeId)
    {
        if (copperName == null || !savedKinds.TryGetValue(stakeId, out long[] saved)) return;
        savedKinds.Remove(stakeId);
        bool samePlace = saved[1] == mine.Position.x && saved[2] == mine.Position.y && saved[3] == mine.Position.z;
        if (samePlace && saved[4] == (long)MineKind.Copper)
        {
            mine.Kind = MineKind.Copper;
            GameHook.Log.LogInfo("Mine at (" + mine.Position.x + ", " + mine.Position.y + ", " + mine.Position.z
                + ") is a copper mine, as the save says");
        }
    }

    // Places a rock, or for a copper mine an ore, where the game would place the stake's
    // sapling, and hands it to the stake as the game hands it a sapling.
    private void PlaceRock(WorldObject stake, FieldWOComponent field, Mine mine)
    {
        GridTransform spot;
        string key;
        string objectName;
        if (mine.Kind == MineKind.Copper)
        {
            objectName = copperName;
            key = CopperChoice.TrackingKey;
            spot = CopperChoice.PlaceCentredOn(stake, worldObjects.GetDescriptionFromName(objectName));
        }
        else
        {
            // With the "random" setting there are several rocks to draw from; with a named
            // rock there is one.
            objectName = rocks[dice.Next(rocks.Length)];
            key = RockChoice.TrackingKey;
            spot = stake.GetTransform();
            spot.pos += GameAccess.PlantOffsetOf(field);
        }

        // An object may stand there that the stake does not know of. Then the stake is
        // handed that object, and no second one is placed on top of it.
        WorldObject rock = ObjectStandingAt(mine.PlotId, key, spot.pos);
        bool rockWasThere = rock.IsValid();
        if (!rockWasThere) rock = worldObjects.SpawnWorldObject(objectName, spot);

        field.SetPlantObject(rock);
        mine.HeldSomething = true;
        mine.HeldRock = true;
        GameHook.Log.LogInfo(Describe(mine) + ": "
            + (rockWasThere ? "took the " + rock.description.worldObjectName + " already standing in it" : "placed " + objectName));
    }

    // The object filed under this key on this plot that stands on exactly this cell, if there is one.
    private WorldObject ObjectStandingAt(ushort plotId, string key, int3 cell)
    {
        foreach (WorldObject rock in plots.tracker.GetWorldObjects(plotId, key))
        {
            if (!rock.IsValid()) continue;
            int3 at = rock.GetTransform().pos;
            if (at.x == cell.x && at.y == cell.y && at.z == cell.z) return rock;
        }
        return default(WorldObject);
    }

    // A stake that was removed, or whose plot is no longer a Miner Zone, is no longer a
    // mine. What it holds stays as it is; only the plugin's note of it is dropped.
    private void ForgetMinesNotSeen()
    {
        if (mineByStakeId.Count == stakeIdsSeen.Count) return;

        stakeIdsToForget.Clear();
        foreach (uint stakeId in mineByStakeId.Keys)
        {
            if (!stakeIdsSeen.Contains(stakeId)) stakeIdsToForget.Add(stakeId);
        }
        foreach (uint stakeId in stakeIdsToForget)
        {
            // A stake that is gone has no model to set back.
            Mine forgotten = mineByStakeId[stakeId];
            if (forgotten.Stake.IsValid()) SetLook(forgotten.Stake, false);
            mineByStakeId.Remove(stakeId);
        }
    }

    private static bool IsMinerZone(PlotInfo plot)
    {
        IPlotConfig config = plot.TryGetConfig();
        return config != null && config.GetPlotConfigType() == PlotConfigNames.MinerZone;
    }

    // A rock or a copper ore: what a mine keeps in its stake.
    private static bool IsMineral(WorldObject worldObject)
    {
        var keys = worldObject.description.plotTrackingKeys;
        return keys.Contains(RockChoice.TrackingKey) || keys.Contains(CopperChoice.TrackingKey);
    }

    private int WaitFor(MineKind kind)
    {
        return kind == MineKind.Copper ? copperWaitTicks : waitTicks;
    }

    private static string KindName(MineKind kind)
    {
        return kind == MineKind.Copper ? "copper" : "stone";
    }

    private static string Describe(Mine mine)
    {
        int3 at = mine.Position;
        return "Mine at (" + at.x + ", " + at.y + ", " + at.z + ") on plot " + mine.PlotId;
    }
}
