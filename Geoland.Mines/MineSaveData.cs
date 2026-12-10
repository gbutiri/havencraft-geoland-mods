// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// MineSaveData: the shape of the plugin's file inside a save.
//
// How it relates to the game: a HavenCraft save is a zip of named files, most of them
// JSON. This is the content of the one file the plugin adds. It lists only the mines
// that are not stone, since stone is what every mine is without a note. Each entry holds
// only numbers of the plugin's own: the object id of the Tree Stake (the game's id
// counter only goes up, so an id is not given to a second object in the same world, as
// read in the game's code), the stake's position, and the kind. The field names are
// written to the file as they are spelled here, so they must not be renamed.
using System.Collections.Generic;

namespace Geoland.Mines;

internal sealed class MineSaveData
{
    /// <summary>How many numbers describe one mine: the stake's id, x, y, z, and the kind.</summary>
    internal const int NumbersPerMine = 5;

    /// <summary>The version of this file's layout.</summary>
    public int version = 1;

    /// <summary>
    /// One entry per mine that is not stone: [stake id, x, y, z, kind]. The kind is the
    /// number of <see cref="MineKind"/>.
    /// </summary>
    public List<long[]> mines = new List<long[]>();
}
