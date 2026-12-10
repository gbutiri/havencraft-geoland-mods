// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// MineSavePart: stores the mines' kinds inside the save file, and reads them back.
//
// How it relates to the game: built on the model of Geoland.PlotLevels\LevelSavePart.cs.
// The game builds a save from parts; each part (the game's ISavable interface) writes one
// named file into the save's zip, and on loading the game hands each part its file. This
// class is one more part, so the kinds travel with the save and need no file of their
// own on disk.
//
// Writing goes through the game: the part asks the mine keeper for the mines that are not
// stone, and when there are none it tells the game it writes nothing, so a player who never
// switches a mine has no file of ours in the saves. Reading does not: the game logs an error when a part's file is missing from a
// save, and every save made without the plugin has none. So the part tells the game it
// has no file to load, and opens the save's zip itself. What it finds waits in
// LoadedMines until the world has loaded and the mine keeper takes it over. A save without
// the file simply has no copper mines.
//
// A save that holds the file loads normally in a game without the plugin: the game only
// opens the files its own parts ask for. Read in the game's code, not yet run.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Geoland.Shared;
using Newtonsoft.Json;

namespace Geoland.Mines;

internal sealed class MineSavePart : ISavable
{
    private const string FileName = "geolandMines.json";

    private static MineSavePart registered;
    private static SaveModule registeredWith;

    private MineSaveData prepared;
    private MineSaveData lastPrepared;

    /// <summary>The plot module of the world this part belongs to, noted when the world is created. Null between worlds.</summary>
    internal static PlotModule Plots { get; set; }

    /// <summary>The save file the game is loading, noted when the load starts (SaveRegistrationPatches).</summary>
    internal static string SaveBeingLoaded { get; set; }

    /// <summary>The mines found in the save being loaded, until the mine keeper takes them. Empty for a new world.</summary>
    internal static List<long[]> LoadedMines { get; private set; } = new List<long[]>();

    /// <summary>
    /// The mine keeper of the world that is loaded. While it is null (before the world has
    /// loaded, or if the keeper could not be made), a save writes back what was read.
    /// </summary>
    internal static MineKeeper Keeper { get; set; }

    /// <summary>True while this world's save system holds the part.</summary>
    internal static bool IsRegistered { get { return registered != null; } }

    /// <summary>Adds the part to a new world's save system.</summary>
    internal static void Register(SaveModule saveModule)
    {
        LoadedMines = new List<long[]>();
        Keeper = null;
        registered = new MineSavePart();
        registeredWith = saveModule;
        saveModule.AddSavable(registered);
    }

    /// <summary>Takes the part out again when the world ends, as the game requires.</summary>
    internal static void Unregister()
    {
        try
        {
            if (registered != null && registeredWith != null) registeredWith.RemoveSavable(registered);
        }
        finally
        {
            registered = null;
            registeredWith = null;
            Plots = null;
            Keeper = null;
            LoadedMines = new List<long[]>();
        }
    }

    public string GetSaveFileName()
    {
        return FileName;
    }

    // No mine of another kind than stone, so nothing to write: then the game puts no file
    // of ours in the save at all, as in every save made without the plugin. The game asks
    // this before it prepares the save and again when it writes it.
    public bool DoesWriteToSave()
    {
        MineKeeper keeper = Keeper;
        return keeper != null ? keeper.HasKindsToSave : LoadedMines.Count > 0;
    }

    public bool ShouldExistInVersion(string saveVersion)
    {
        return true;
    }

    // False sends the game to LoadWithoutFile below instead of looking for the file.
    public bool DoesLoadFromFile()
    {
        return false;
    }

    // The game calls this for every part in turn and does not catch what a part throws:
    // an error here would stop the whole save. So nothing may leave this method. If the
    // mines cannot be prepared, those of the last good save are written again.
    public void PrepareSaveMainThread()
    {
        try
        {
            prepared = Keeper != null ? Keeper.ToSaveData() : FromLoaded();
            lastPrepared = prepared;
        }
        catch (Exception e)
        {
            prepared = lastPrepared ?? FromLoaded();
            GameHook.Log.LogError("Could not prepare the mine kinds for saving. "
                + "This save holds them as they were at the last good save: " + e);
        }
    }

    public void PrepareSaveParallel()
    {
    }

    public void WritePreparedDataToSave(Stream stream, JsonSerializer jsonSerializer)
    {
        using (var writer = new StreamWriter(stream))
        {
            writer.Write(JsonConvert.SerializeObject(prepared ?? new MineSaveData()));
        }
        prepared = null;
    }

    public void ReadFromSave(Stream stream, JsonSerializer jsonSerializer, string saveVersion)
    {
        throw new NotSupportedException("Not used: this part reads its own file in LoadWithoutFile.");
    }

    public void LoadWithoutFile(string saveVersion)
    {
        LoadedMines = new List<long[]>();
        string path = SaveBeingLoaded;
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
        try
        {
            // The game has the save open as well, so it is opened for shared reading.
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
            {
                ZipArchiveEntry entry = zip.GetEntry(FileName);
                if (entry == null) return;

                using (var reader = new StreamReader(entry.Open()))
                {
                    MineSaveData data = JsonConvert.DeserializeObject<MineSaveData>(reader.ReadToEnd());
                    if (data?.mines == null) return;
                    foreach (long[] mine in data.mines)
                    {
                        if (mine != null && mine.Length >= MineSaveData.NumbersPerMine) LoadedMines.Add(mine);
                    }
                }
            }
            GameHook.Log.LogInfo("loaded " + LoadedMines.Count + " mines of another kind than stone from the save");
        }
        catch (Exception e)
        {
            LoadedMines = new List<long[]>();
            GameHook.Log.LogError("Could not read the mine kinds from the save; every mine starts as stone: " + e);
        }
    }

    public void Destroy()
    {
    }

    private static MineSaveData FromLoaded()
    {
        var data = new MineSaveData();
        data.mines.AddRange(LoadedMines);
        return data;
    }
}
