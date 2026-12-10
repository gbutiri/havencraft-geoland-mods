// SPDX-License-Identifier: MIT
// Part of the Geoland library: unofficial, fan-made mods for HavenCraft.
// HavenCraft is the work of Dionic Software; this project is not affiliated with them.
//
// SaveRegistrationPatches: puts the plugin's save part in place for each world, and takes
// it out again.
//
// How it relates to the game: the same three hooks that Geoland.PlotLevels uses for its
// own save part, and for the same reasons (see Geoland.PlotLevels\SaveRegistrationPatches.cs).
// The game's save module is not one of the world's modules, so it is picked up from the
// arguments of the plot module's constructor, which runs once for each world, before the
// save is loaded. The part is taken out when that plot module is destroyed. And the
// path of the save being loaded is noted when loading starts, because the game keeps it
// nowhere that a plugin can reach. Without these hooks (see GameAccess) the plugin keeps
// no mine kinds at all, and every mine is stone.
using System;
using System.Reflection;
using Geoland.Shared;
using HarmonyLib;

namespace Geoland.Mines;

internal static class SaveRegistrationPatches
{
    /// <summary>
    /// True when all three patches below are on the game's methods. Asked after the
    /// plugin has applied its patches: one that failed is reported by the patch loader,
    /// and the part would then be half in place.
    /// </summary>
    internal static bool AllApplied()
    {
        return IsPatched(GameAccess.PlotModuleConstructor)
            && IsPatched(AccessTools.Method(typeof(PlotModule), nameof(PlotModule.Destroy)))
            && IsPatched(GameAccess.LoadStarted);
    }

    private static bool IsPatched(MethodBase method)
    {
        Patches patches = method == null ? null : Harmony.GetPatchInfo(method);
        if (patches == null) return false;
        foreach (Patch patch in patches.Prefixes)
        {
            if (patch.owner == Plugin.Id) return true;
        }
        foreach (Patch patch in patches.Postfixes)
        {
            if (patch.owner == Plugin.Id) return true;
        }
        return false;
    }

    // A new world: add the save part.
    [HarmonyPatch]
    private static class WorldStarted
    {
        private static bool Prepare()
        {
            return GameAccess.CanKeepKinds;
        }

        private static MethodBase TargetMethod()
        {
            return GameAccess.PlotModuleConstructor;
        }

        private static void Prefix(SaveModule saveModule)
        {
            try
            {
                MineSavePart.Register(saveModule);
            }
            catch (Exception e)
            {
                GameHook.Log.LogError("Could not add the mine kinds to the save system; mines will not keep their kind: " + e);
            }
        }

        private static void Postfix(PlotModule __instance)
        {
            MineSavePart.Plots = __instance;
        }
    }

    // The world ends: take the save part out.
    [HarmonyPatch(typeof(PlotModule), nameof(PlotModule.Destroy))]
    private static class WorldEnded
    {
        private static bool Prepare()
        {
            return GameAccess.CanKeepKinds;
        }

        private static void Prefix(PlotModule __instance)
        {
            // Only the world the part belongs to, as in PlotLevels.
            if (MineSavePart.Plots != null && MineSavePart.Plots != __instance) return;
            try
            {
                MineSavePart.Unregister();
            }
            catch (Exception e)
            {
                GameHook.Log.LogError("Could not take the mine kinds out of the save system: " + e);
            }
        }
    }

    // A save is about to be loaded: note which file, so the save part can read its own
    // file from it (see MineSavePart for why it reads the file itself).
    [HarmonyPatch]
    private static class LoadStarted
    {
        private static bool Prepare()
        {
            return GameAccess.CanKeepKinds;
        }

        private static MethodBase TargetMethod()
        {
            return GameAccess.LoadStarted;
        }

        private static void Prefix(string slotPath)
        {
            MineSavePart.SaveBeingLoaded = slotPath;
        }
    }
}
