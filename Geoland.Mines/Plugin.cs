// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// Plugin: the entry point of Geoland.Mines, and its settings.
//
// What the plugin does: in HavenCraft a rock that has been mined out is gone for good,
// so a village's stone runs out near home. This plugin makes a mine out of two things
// the game already has. A Tree Stake that stands on a Miner Zone is a mine. The plugin
// keeps one of the game's own rocks standing in it, and puts a new one there some time
// after the last was mined out. A mine can instead be a copper mine, with one of the
// game's copper ore objects in it. The villagers of the Miner Zone mine a stone mine with
// the game's own "Mine Rocks" order and a copper mine with its "Mine Copper" order. A Tree
// Stake on any other plot is left entirely alone.
//
// How it relates to the game: BepInEx, the mod loader, creates this class when the game
// starts. It reads the settings and checks that the private parts of the game the plugin
// relies on are still there (GameAccess). Its own patches are the three that keep each
// mine's kind in the save (SaveRegistrationPatches), as Geoland.PlotLevels does for its
// levels. The two that every Geoland plugin applies, from the shared code (RegisterModPatch
// and AnnounceModPatch), come on top of them. Everything else runs from MinesMod, on the
// game's own "world loaded" and "every frame" calls. Version 0.1.0 was run in the game: stakes got their rocks and the next ones
// followed. Version 0.2.0 added copper mines: the player aims at a mine and presses a key
// (N), and the mine switches between stone and copper. Seen in the released game (Alpha
// 7.0.6) with version 0.2.0: stone and copper rocks appearing after the wait, the switch
// with its notice, villagers mining in the mines, and each mine still of its kind after a
// save and a load.
//
// What a mine is, in full: a Tree Stake on a Miner Zone, of a kind. Stone is the kind of
// every mine; copper is what the player switches it to. The kind is kept in the save.
using BepInEx;
using BepInEx.Configuration;
using Geoland.Shared;
using UnityEngine.InputSystem;

namespace Geoland.Mines;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BaseUnityPlugin
{
    /// <summary>Names the plugin to the mod loader, and names its settings file.</summary>
    public const string Id = "geoland.havencraft.mines";
    public const string Name = "Geoland.Mines";
    public const string Version = "0.2.0";

    private const string SettingsSection = "Mines";

    internal static ConfigEntry<bool> Enabled { get; private set; }
    internal static ConfigEntry<string> Rock { get; private set; }
    internal static ConfigEntry<int> WaitTicks { get; private set; }
    internal static ConfigEntry<string> CopperRock { get; private set; }
    internal static ConfigEntry<int> CopperWaitTicks { get; private set; }
    internal static ConfigEntry<Key> SwitchKey { get; private set; }

    private void Awake()
    {
        GameHook.Log = Logger;

        Enabled = Config.Bind(SettingsSection, "Enabled", true,
            "Keep a rock standing in every Tree Stake that is placed on a Miner Zone. Tree Stakes on other plots are never touched.");
        Rock = Config.Bind(SettingsSection, "Rock", RockChoice.Default,
            "Which of the game's rocks appears in a mine: one rock by its internal name, or random. "
            + "rockC (the default) is the medium rock and gives 45 stone. rockD and rockE are small and give 21 each. "
            + "random picks afresh each time, a medium or a small rock with an even chance. "
            + "rockA and rockB are two cells wide and give 65. A Tree Stake covers three by three cells in the game's data, "
            + "so they should lie inside it, a little off centre; that has not been seen in the game. random never picks them. "
            + "Anything else is treated as " + RockChoice.Default + ", with a line in the log.");
        WaitTicks = Config.Bind(SettingsSection, "WaitTicks", MineKeeper.DefaultWaitTicks,
            "How long an empty mine waits before its next rock appears, in game ticks. The game counts 100 ticks a second "
            + "while it is not paused. The default, 21000, is the time a berry bush takes to refill: three and a half minutes "
            + "of play, or a little under three and a half hours on the game's clock at its usual day length. "
            + "Values below " + MineKeeper.ShortestWaitTicks + " are treated as " + MineKeeper.ShortestWaitTicks + ". "
            + "The wait is not kept in the save: after loading, an empty mine waits the whole time again.");
        CopperRock = Config.Bind(SettingsSection, "CopperRock", CopperChoice.Default,
            "Which of the game's copper ore objects appears in a copper mine, by its internal name: copperOreA (the default) "
            + "and copperOreB are three by three cells, copperOreC is two by two. Each gives 171 ore. "
            + "Anything else is treated as " + CopperChoice.Default + ", with a line in the log.");
        CopperWaitTicks = Config.Bind(SettingsSection, "CopperWaitTicks", MineKeeper.DefaultWaitTicks,
            "How long an empty copper mine waits before its next ore appears, in game ticks (100 a second). "
            + "Values below " + MineKeeper.ShortestWaitTicks + " are treated as " + MineKeeper.ShortestWaitTicks + ". "
            + "Like the stone wait, it is not kept in the save.");
        SwitchKey = Config.Bind(SettingsSection, "SwitchKey", Key.N,
            "Aim at a mine, the Tree Stake or the rock in it, and press this key to switch it between stone and copper. "
            + "A rock or ore standing in it is taken away. None switches the key off. "
            + "N is not used by the game's default bindings. The key is ignored while typing in a text field or with a menu open.");

        GameAccess.Resolve();
        if (!GameAccess.CanKeepKinds)
        {
            Logger.LogWarning("The kinds of the mines cannot be kept in the save in this version of the game. "
                + "Every mine stays stone, and the switch key is off.");
        }
        GameHook.CreateMod = () => new MinesMod();
        GameHook.ApplyPatches(Id, Name + " " + Version);
    }
}
