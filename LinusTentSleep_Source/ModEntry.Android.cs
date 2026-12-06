using HarmonyLib;
using StardewModdingAPI;

namespace LinusTentSleep;

public sealed class ModEntry : Mod
{
    internal static ModConfig Config { get; private set; } = new();

    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();

        // Migrate the bed area shipped by earlier Android builds. The previous
        // rectangle accidentally overlapped Linus's standing tile at (2, 2).
        bool oldBedArea =
            (Config.LinusBedMinX == 2 && Config.LinusBedMaxX == 3 &&
             Config.LinusBedMinY == 2 && Config.LinusBedMaxY == 2)
            || (Config.LinusBedMinX == 0 && Config.LinusBedMaxX == 1 &&
                Config.LinusBedMinY == 3 && Config.LinusBedMaxY == 5);

        if (oldBedArea)
        {
            Config.LinusBedMinX = 2;
            Config.LinusBedMaxX = 3;
            Config.LinusBedMinY = 3;
            Config.LinusBedMaxY = 4;
            helper.WriteConfig(Config);
            Monitor.Log("Migrated the sleep interaction to Linus's bedroll tiles (2..3, 3..4).", LogLevel.Info);
        }

        Harmony harmony = new(ModManifest.UniqueID);
        TentPatches.Apply(harmony, Monitor);

        Monitor.Log(
            "Linus Tent Sleep loaded. Linus tent sleep: " + Config.AllowSleepingInLinusTent
            + "; persistent player tent: " + Config.KeepPlayerTentOvernight,
            LogLevel.Info);
    }
}
