// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// MinesMod: what the plugin does when a world has loaded, its once-a-second look at the
// mines, and the key that switches a mine between stone and copper.
//
// How it relates to the game: the game calls this class when a world has finished
// loading and again every frame (see Shared\RegisterModPatch.cs), and gives each loaded
// world a new one. On "world loaded" the settings are checked against the running game
// and the player is told what a mine is, if the world has a Miner Zone to put one on.
// The every-frame call only compares the clock; about once a second it lets MineKeeper
// look at the mines. If that look ever fails, the error is written to the log
// once and the plugin stops for this world; the game goes on as it does without it.
//
// The switch key: every frame the plugin asks whether the key went down. If it did, it asks
// the game's world object module which objects the crosshair ray passes through, the same
// list the game uses for the player's own hand actions, with the same reach, nearest
// first. The first that is a mine's Tree Stake, or the rock or ore standing in one, is the
// mine to switch. The key counts only while the keyboard belongs to the game world: not in
// a text field, not with a menu open. In a multiplayer game only the host's plugin knows
// of any mines (see MineKeeper), so a guest's key finds none.
//
// The look of a mine (released in Geoland.Mines 0.2.1): MineKeeper listens to the world object
// module's "model loaded" event to give a mine's stake its look. The game has no "world
// ended" call for a mod, but it calls OnGameLoaded for each world, so the listening of the
// last world is stopped there, before the new world's is started.
using System;
using System.Collections.Generic;
using Dionic.ModAPI_1;
using Geoland.Shared;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geoland.Mines;

internal sealed class MinesMod : IMod
{
    // How often the plugin looks at the mines, in seconds.
    private const float LookSeconds = 1f;

    // How far the crosshair reaches for a mine, in the game's own units: the same as for
    // the game's hand actions.
    private const float AimReach = 5f;

    private MineKeeper keeper;
    private PlayerCharacterModule players;
    private WorldObjectModule worldObjects;
    private InputModule input;
    private Game game;
    private bool switchEnabled;
    private readonly List<(IPlayerSelectable, float)> aimedAt = new List<(IPlayerSelectable, float)>();
    private float nextLook;
    private bool stopped;

    public void OnGameLoaded(Game game)
    {
        // Nothing of the last world may be carried into this one.
        keeper?.Unsubscribe();
        keeper = null;
        stopped = false;
        switchEnabled = false;
        MineSavePart.Keeper = null;
        this.game = game;
        if (!Plugin.Enabled.Value || !GameAccess.Available) return;
        try
        {
            worldObjects = GameHook.Module<WorldObjectModule>();
            string[] rocks = RockChoice.FromSettings(worldObjects);
            if (rocks == null) return;

            int waitTicks = Plugin.WaitTicks.Value;
            if (waitTicks < MineKeeper.ShortestWaitTicks)
            {
                GameHook.Log.LogWarning("The WaitTicks setting is " + waitTicks
                    + "; using " + MineKeeper.ShortestWaitTicks + ".");
                waitTicks = MineKeeper.ShortestWaitTicks;
            }

            int copperWaitTicks = Plugin.CopperWaitTicks.Value;
            if (copperWaitTicks < MineKeeper.ShortestWaitTicks)
            {
                GameHook.Log.LogWarning("The CopperWaitTicks setting is " + copperWaitTicks
                    + "; using " + MineKeeper.ShortestWaitTicks + ".");
                copperWaitTicks = MineKeeper.ShortestWaitTicks;
            }
            string copperName = CopperChoice.FromSettings(worldObjects);

            // Kinds are only worth having if they can be kept: the game must have what the
            // save part needs, all three of its patches must be on, and the part must have
            // been added to this world's save. Otherwise every mine is stone and the key is off.
            bool kindsKept = GameAccess.CanKeepKinds && SaveRegistrationPatches.AllApplied() && MineSavePart.IsRegistered;
            if (!kindsKept)
            {
                GameHook.Log.LogWarning("Mine kinds cannot be saved in this world (the save part is not in place): "
                    + "every mine is stone, and the switch key is off.");
                copperName = null;
            }

            players = GameHook.Module<PlayerCharacterModule>();
            keeper = new MineKeeper(GameHook.Module<PlotModule>(), worldObjects, GameHook.Module<SimulationModule>(),
                rocks, waitTicks, copperName, copperWaitTicks, MineSavePart.LoadedMines);
            MineSavePart.Keeper = keeper;
            keeper.Subscribe();
            nextLook = Time.unscaledTime + LookSeconds;
            GameHook.Log.LogInfo("Mines are ready for this world: " + RockChoice.Describe(rocks) + " after " + waitTicks + " ticks"
                + (copperName != null ? "; copper mines: " + copperName + " after " + copperWaitTicks + " ticks" : "; no copper mines"));

            // The key needs the saved kinds (copperName is null without them), the input
            // module (to know that no menu is open) and an ore to place. Without any of
            // them every mine stays stone.
            if (GameAccess.CanReadInput && copperName != null && Plugin.SwitchKey.Value != Key.None)
            {
                input = GameAccess.InputOf(GameHook.Module<PlayerActionModule>());
                switchEnabled = input != null;
            }

            // The main menu loads a world too, with no player in it. Say nothing there,
            // and nothing in a world that has no Miner Zone to put a mine on.
            if (players.TryGetMainPlayer() != null && keeper.AnyMinerZone())
            {
                game.notifications.Show("Geoland Mines " + Plugin.Version
                    + " active. A Tree Stake placed on a Miner Zone is a mine: a rock appears in it for your miners, "
                    + "and a new one some time after it is mined out."
                    + (switchEnabled
                        ? " Aim at a mine and press " + Plugin.SwitchKey.Value + " to switch it between stone and copper."
                        : ""));
            }
        }
        catch (Exception e)
        {
            keeper = null;
            GameHook.Log.LogError("Could not set up mines for this world: " + e);
        }
    }

    public void UpdateFrame(Game game)
    {
        if (keeper == null || stopped) return;
        if (switchEnabled)
        {
            // The game's mod loop does not catch what this throws, so it is caught here. An
            // error switches the key off for this world, with one line in the log.
            try
            {
                if (SwitchKeyPressed()) SwitchMineAimedAt();
            }
            catch (Exception e)
            {
                switchEnabled = false;
                GameHook.Log.LogError("The switch key is off for this world after an error: " + e);
            }
        }
        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + LookSeconds;
        try
        {
            if (players.TryGetMainPlayer() == null) return;
            keeper.LookAtMines();
        }
        catch (Exception e)
        {
            stopped = true;
            GameHook.Log.LogError("Mines switched off for this world after an error: " + e);
        }
    }

    // The switch key counts only while the keyboard belongs to the game world: not while
    // typing in chat or another text field, and not while a menu is open.
    private bool SwitchKeyPressed()
    {
        // "None" in the settings file switches the key off. The keyboard cannot be asked
        // about that key: it throws.
        Key key = Plugin.SwitchKey.Value;
        Keyboard keyboard = Keyboard.current;
        if (key == Key.None || keyboard == null || !keyboard[key].wasPressedThisFrame) return false;
        if (InputModule.IsTextFieldActive() || input.modalManager.IsGameModal()) return false;
        return true;
    }

    private void SwitchMineAimedAt()
    {
        try
        {
            if (players.TryGetMainPlayer() == null) return;

            aimedAt.Clear();
            worldObjects.GetLookedAtPlayerSelectables(aimedAt, AimReach);
            aimedAt.Sort((a, b) => a.Item2.CompareTo(b.Item2));

            bool aimedAtOtherStake = false;
            foreach ((IPlayerSelectable selectable, float distance) in aimedAt)
            {
                if (!(selectable is WorldObject aimed)) continue;
                if (keeper.TryFindMine(aimed, out MineKeeper.Mine mine))
                {
                    game.notifications.Show(keeper.Switch(mine));
                    return;
                }
                if (MineKeeper.IsStake(aimed)) aimedAtOtherStake = true;
            }
            // Aimed at anything else, the key does nothing. A Tree Stake that is not a mine
            // gets one short line, since that is the likely mistake. But only when the line is
            // true: before the mines have been looked at once, or in a game where the plugin
            // does not know of the mines (a guest's), the stake may well be a mine.
            if (!aimedAtOtherStake || !keeper.LookedAtOnce) return;
            bool? hosting = GameAccess.IsHostOrSingleplayer();
            if (hosting == true)
            {
                game.notifications.Show("That Tree Stake is not on a Miner Zone, so it is not a mine.");
            }
            else if (hosting == false)
            {
                game.notifications.Show("In a game you have joined the mines are kept by the host.");
            }
        }
        catch (Exception e)
        {
            GameHook.Log.LogError("Switching a mine failed: " + e);
            game.notifications.Show("Geoland Mines: that failed, see the BepInEx log.");
        }
    }
}
