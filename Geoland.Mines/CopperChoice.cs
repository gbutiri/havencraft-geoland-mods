// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// CopperChoice: which of the game's copper ore objects a copper mine gets, and where in the
// stake it stands.
//
// How it relates to the game: the game's data defines copper ore objects that the Miner
// Zone's "Mine Copper" order works on; all carry the plot tracking key "copperOre". This
// plugin offers three of them: copperOreA and copperOreB, three by three cells, and
// copperOreC, two by two. The game's data also has two larger outcrops, copperOreMountainA
// and copperOreMountainB, that grow back by themselves and never run out. They are left out
// on purpose: an outcrop never empties, so the mine's wait would never start again. The
// plugin names an object and asks the game to place it; it brings no ore of its own.
//
// Where it stands: a Tree Stake covers three by three cells in the game's data, so these
// three fit inside it. Rocks are placed one cell in from the stake's corner, which is the
// stake's middle for a one-cell rock. A larger object is placed so that its centre is the
// stake's centre: for the three by three ore, on the stake's own corner cell; for the two
// by two ore, one cell in with a fine offset of half a cell back, which the game's position
// type allows. All of this is read in the game's data and code. Seen in the released game
// (Alpha 7.0.6, version 0.2.0 of the plugin): the default ore, copperOreA, appearing in a
// stake after the wait, and villagers mining it out. copperOreB and copperOreC have not been
// seen in the game.
using System;
using Geoland.Shared;
using Unity.Mathematics;
using UnityEngine;

namespace Geoland.Mines;

internal static class CopperChoice
{
    /// <summary>The setting unless the player changes it.</summary>
    internal const string Default = "copperOreA";

    // The tracking key the game files copper ore under on a plot, and that its "Mine Copper"
    // order looks for.
    internal const string TrackingKey = PlotWOTrackingKeys.copperOre;

    private static readonly string[] copperNames = { "copperOreA", "copperOreB", "copperOreC" };

    /// <summary>
    /// The copper ore a mine gets, from the settings. A name the setting does not know is
    /// replaced by the default. Returns null, with a line in the log, if this version of the
    /// game has no such object, so that mines cannot be switched to copper.
    /// </summary>
    internal static string FromSettings(WorldObjectModule worldObjects)
    {
        string wanted = (Plugin.CopperRock.Value ?? "").Trim();
        string named = Array.Find(copperNames, name => string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase));
        if (named == null)
        {
            GameHook.Log.LogWarning("The CopperRock setting is '" + wanted + "', which is none of "
                + string.Join(", ", copperNames) + ". Using " + Default + ".");
            named = Default;
        }
        if (IsMinableCopper(worldObjects, named)) return named;

        GameHook.Log.LogWarning("This version of the game has no minable copper ore named " + named
            + ". Mines cannot be switched to copper.");
        return null;
    }

    /// <summary>
    /// Where to place the named ore so that its centre is the stake's centre: the cell, and
    /// the fine offset within it. The ore is placed with no turn.
    /// </summary>
    internal static GridTransform PlaceCentredOn(WorldObject stake, WorldObjectDescription ore)
    {
        Vector3Int stakeSize = stake.GetSizeVec();
        Vector3Int oreSize = ore.GetSizeVec("");
        int3 corner = stake.GetTransform().pos;

        float halfGapX = (stakeSize.x - oreSize.x) / 2f;
        float halfGapZ = (stakeSize.z - oreSize.z) / 2f;
        int cellX = (int)Math.Ceiling(halfGapX);
        int cellZ = (int)Math.Ceiling(halfGapZ);
        var offset = new Vector3(InRange(halfGapX - cellX), 0f, InRange(halfGapZ - cellZ));
        return new GridTransform(new int3(corner.x + cellX, corner.y, corner.z + cellZ), 0, offset);
    }

    // The game's position type takes a fine offset only within a range. Outside it the
    // object is placed on the cell, a little off centre.
    private static float InRange(float offset)
    {
        return offset < GridTransform.xzOffsetMin || offset > GridTransform.xzOffsetMax ? 0f : offset;
    }

    // True when the running game defines this object and files it under the key its
    // "Mine Copper" order looks for.
    private static bool IsMinableCopper(WorldObjectModule worldObjects, string name)
    {
        WorldObjectDescription description = worldObjects.TryGetDescription(name);
        return description != null && description.plotTrackingKeys.Contains(TrackingKey);
    }
}
