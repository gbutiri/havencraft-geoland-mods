// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// MineKind: what a mine keeps standing in its Tree Stake.
//
// How it relates to the game: nothing here is the game's. A mine is a Tree Stake on a
// Miner Zone; its kind is only the plugin's own note of which of the game's objects to
// place in it. Stone is the kind of every mine until the player switches it. The numbers
// are written into the save (see MineSaveData), so they must not be changed.
namespace Geoland.Mines;

internal enum MineKind
{
    /// <summary>One of the game's rocks, mined with the "Mine Rocks" order. Every mine starts as this.</summary>
    Stone = 0,

    /// <summary>One of the game's copper ore objects, mined with the "Mine Copper" order.</summary>
    Copper = 1,
}
