// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// GameAccess: the one place where this plugin reaches into a private part of the game.
//
// How it relates to the game: the reaches fall into three groups, and the plugin can lose
// one without losing the others.
//  - Placing rocks. A Tree Stake is a field. When a villager sows a field, the game places
//    the plant at the field's own position moved by an offset from the field's
//    definition, which for the Tree Stake is its middle cell. The field keeps that
//    definition in a private field. The plugin reads the offset from there, so a rock goes
//    exactly where the game would put a sapling, whatever a later game version makes of the
//    stake's shape. Without it the plugin places nothing, and the game behaves exactly as it
//    does without the plugin.
//  - Keeping the kinds of the mines in the save file. The plot module's constructor and the
//    start of loading a save are patched, as Geoland.PlotLevels does, so that a small file
//    is stored in the save and read back. Without these, no mine can be switched: a kind
//    that is forgotten at the next load would be worse than none. Every mine stays stone,
//    and the log says so.
//  - The switch key. The game's input module is held, privately, by the player action
//    module; it tells the plugin whether a menu is open. Without it the key is off.
//  - Telling a guest from a host. The game's orchestrator is kept in a private static
//    field; its network module says whether this game is the host's or single-player.
//    Without it the plugin says nothing when the key is pressed at a Tree Stake it does
//    not know.
// Everything is found by name once, at start-up, and the log says what is missing.
using System.Reflection;
using Geoland.Shared;
using Unity.Mathematics;

namespace Geoland.Mines;

internal static class GameAccess
{
    private const string NeededForRocks = "placing a rock in the middle of a Tree Stake";
    private const string NeededForKinds = "keeping the kinds of the mines in the save file";
    private const string NeededForTheKey = "the key that switches a mine between stone and copper";
    private const string NeededForTheNotice = "telling a guest that the host keeps the mines";

    private const string FieldDefinitionField = "desc";

    private static FieldInfo fieldDefinition;
    private static FieldInfo inputModule;
    private static FieldInfo orchestratorInstance;

    /// <summary>Creates the plot module, once for each world.</summary>
    internal static ConstructorInfo PlotModuleConstructor { get; private set; }

    /// <summary>Starts loading a save file. Its argument is the file's path.</summary>
    internal static MethodInfo LoadStarted { get; private set; }

    /// <summary>False when the game no longer has what this plugin reaches for to place rocks.</summary>
    internal static bool Available { get { return fieldDefinition != null; } }

    /// <summary>False when the kinds of the mines cannot be stored in the save file.</summary>
    internal static bool CanKeepKinds { get; private set; }

    /// <summary>False when the game's input module cannot be reached, so the switch key cannot be used.</summary>
    internal static bool CanReadInput { get { return inputModule != null; } }

    /// <summary>Looks everything up. Called once, when the plugin starts.</summary>
    internal static void Resolve()
    {
        fieldDefinition = GameMembers.Field(typeof(FieldWOComponent), FieldDefinitionField,
            typeof(FieldWOCDescription), NeededForRocks);

        PlotModuleConstructor = GameMembers.Constructor(typeof(PlotModule), NeededForKinds);
        System.Type loadingManager = GameMembers.HiddenType("LoadingManager", NeededForKinds);
        if (loadingManager != null) LoadStarted = GameMembers.Method(loadingManager, "ExecuteLoad", NeededForKinds);
        CanKeepKinds = PlotModuleConstructor != null && LoadStarted != null;

        inputModule = GameMembers.Field(typeof(PlayerActionModule), "inputModule", typeof(InputModule), NeededForTheKey);
        orchestratorInstance = GameMembers.Field(typeof(GameOrchestrator), "instance", typeof(GameOrchestrator), NeededForTheNotice);
    }

    /// <summary>
    /// True when this is a single-player game or its host, false for a guest in someone
    /// else's game, null when the game cannot be asked.
    /// </summary>
    internal static bool? IsHostOrSingleplayer()
    {
        if (orchestratorInstance == null) return null;
        var orchestrator = (GameOrchestrator)orchestratorInstance.GetValue(null);
        ReplicationModule replication = orchestrator?.networkModule?.replicationModule;
        return replication?.IsHostOrSingleplayer();
    }

    /// <summary>
    /// How far from a field's own position the game places what grows in it, in cells.
    /// </summary>
    internal static int3 PlantOffsetOf(FieldWOComponent field)
    {
        return ((FieldWOCDescription)fieldDefinition.GetValue(field)).plantOffset;
    }

    /// <summary>The game's input module, as held by the player action module.</summary>
    internal static InputModule InputOf(PlayerActionModule playerActions)
    {
        return (InputModule)inputModule.GetValue(playerActions);
    }
}
