using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace LinusTentSleep;

internal static class TentPatches
{
    internal static void Apply(Harmony harmony, IMonitor monitor)
    {
        Patch(
            harmony,
            FindCheckAction(),
            prefix: new HarmonyMethod(typeof(TentPatches), nameof(CheckActionPrefix)),
            monitor: monitor,
            description: "GameLocation.checkAction");

        Patch(
            harmony,
            AccessTools.Method(typeof(GameLocation), nameof(GameLocation.answerDialogueAction),
                new[] { typeof(string), typeof(string[]) }),
            prefix: new HarmonyMethod(typeof(TentPatches), nameof(AnswerDialogueActionPrefix)),
            monitor: monitor,
            description: "GameLocation.answerDialogueAction");

        Patch(
            harmony,
            AccessTools.Method(typeof(LargeTerrainFeature), nameof(LargeTerrainFeature.dayUpdate), new[] { typeof(GameLocation) }),
            postfix: new HarmonyMethod(typeof(TentPatches), nameof(LargeTerrainFeatureDayUpdatePostfix)),
            monitor: monitor,
            description: "LargeTerrainFeature.dayUpdate");

        Patch(
            harmony,
            AccessTools.Method(typeof(GameLocation), nameof(GameLocation.cleanupBeforeSave), Type.EmptyTypes),
            prefix: new HarmonyMethod(typeof(TentPatches), nameof(CleanupBeforeSavePrefix)),
            postfix: new HarmonyMethod(typeof(TentPatches), nameof(CleanupBeforeSavePostfix)),
            monitor: monitor,
            description: "GameLocation.cleanupBeforeSave");
    }

    private static MethodBase? FindCheckAction()
    {
        // Resolve xTile types by reflection so the build only needs the game/SMAPI reference
        // assemblies. Android SMAPI supplies TMXTile at runtime.
        return typeof(GameLocation)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(method =>
            {
                if (method.Name != nameof(GameLocation.checkAction))
                    return false;

                ParameterInfo[] parameters = method.GetParameters();
                return parameters.Length == 3
                    && parameters[0].ParameterType.FullName == "xTile.Dimensions.Location"
                    && parameters[1].ParameterType.FullName == "xTile.Dimensions.Rectangle"
                    && parameters[2].ParameterType == typeof(Farmer);
            });
    }

    private static void Patch(
        Harmony harmony,
        MethodBase? original,
        HarmonyMethod? prefix = null,
        HarmonyMethod? postfix = null,
        IMonitor? monitor = null,
        string description = "unknown method")
    {
        if (original is null)
        {
            monitor?.Log("Couldn't find patch target: " + description, LogLevel.Error);
            return;
        }

        harmony.Patch(original, prefix: prefix, postfix: postfix);
        monitor?.Log("Patched " + description, LogLevel.Trace);
    }

    private static bool CheckActionPrefix(GameLocation __instance, object? __0, Farmer __2)
    {
        if (!ModEntry.Config.AllowSleepingInLinusTent
            || __2 is null
            || !IsLinusTent(__instance)
            || !IsConfiguredBedTile(__0))
        {
            return true;
        }

        if (Game1.newDay || !Game1.shouldTimePass() || !__2.hasMoved || __2.passedOut)
            return true;

        __instance.createQuestionDialogue(
            Game1.content.LoadString("Strings\\Locations:FarmHouse_Bed_GoToSleep"),
            __instance.createYesNoResponses(),
            "Sleep",
            null);

        return false;
    }

    private static void AnswerDialogueActionPrefix(GameLocation __instance, string questionAndAnswer)
    {
        if (ModEntry.Config.AllowSleepingInLinusTent
            && IsLinusTent(__instance)
            && string.Equals(questionAndAnswer, "Sleep_Yes", StringComparison.Ordinal))
        {
            Game1.player.isInBed.Value = true;
            Game1.player.sleptInTemporaryBed.Value = true;
        }
    }

    private static bool IsLinusTent(GameLocation location)
    {
        return string.Equals(location.NameOrUniqueName, "Tent", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsConfiguredBedTile(object? tile)
    {
        if (tile is null)
            return false;

        int? x = ReadCoordinate(tile, "X");
        int? y = ReadCoordinate(tile, "Y");
        if (x is null || y is null)
            return false;

        ModConfig config = ModEntry.Config;
        return x.Value >= Math.Min(config.LinusBedMinX, config.LinusBedMaxX)
            && x.Value <= Math.Max(config.LinusBedMinX, config.LinusBedMaxX)
            && y.Value >= Math.Min(config.LinusBedMinY, config.LinusBedMaxY)
            && y.Value <= Math.Max(config.LinusBedMinY, config.LinusBedMaxY);
    }

    private static int? ReadCoordinate(object instance, string name)
    {
        Type type = instance.GetType();
        object? value = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public)?.GetValue(instance)
            ?? type.GetField(name, BindingFlags.Instance | BindingFlags.Public)?.GetValue(instance);
        return value is int number ? number : null;
    }

    private static void LargeTerrainFeatureDayUpdatePostfix(LargeTerrainFeature __instance)
    {
        if (ModEntry.Config.KeepPlayerTentOvernight
            && __instance is Tent tent
            && tent.health.Value <= 0)
        {
            tent.health.Value = 5;
        }
    }

    private static void CleanupBeforeSavePrefix(GameLocation __instance, out List<Tent> __state)
    {
        __state = ModEntry.Config.KeepPlayerTentOvernight
            ? __instance.largeTerrainFeatures.OfType<Tent>().ToList()
            : new List<Tent>();
    }

    private static void CleanupBeforeSavePostfix(GameLocation __instance, List<Tent> __state)
    {
        if (!ModEntry.Config.KeepPlayerTentOvernight || __state is not { Count: > 0 })
            return;

        foreach (Tent tent in __state)
        {
            if (!__instance.largeTerrainFeatures.Contains(tent))
                __instance.largeTerrainFeatures.Add(tent);
        }
    }
}
