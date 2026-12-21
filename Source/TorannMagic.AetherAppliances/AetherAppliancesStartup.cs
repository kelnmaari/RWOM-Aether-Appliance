using HarmonyLib;
using RimWorld;
using TorannMagic.AetherFlow;
using Verse;

namespace TorannMagic.AetherAppliances
{
    [StaticConstructorOnStartup]
    public static class AetherAppliancesStartup
    {
        public static readonly string[] RegisteredDefNames =
        {
            "TM_AA_Smithy",
            "TM_AA_Stove",
            "TM_AA_Smelter",
            "TM_AA_MachiningTable",
            "TM_AA_Crematorium",
            "TM_AA_Refinery",
            "TM_AA_StandingLamp",
            "TM_AA_WallLamp",
            "TM_AA_FloodLight",
            "TM_AA_SunLamp",
            "TM_AA_Heater",
            "TM_AA_Cooler",
            "TM_AA_Generator"
        };

        private static bool initialized;

        static AetherAppliancesStartup()
        {
            EnsureInitialized();
        }

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            for (int i = 0; i < RegisteredDefNames.Length; i++)
            {
                AetherFlowToggleUtility.RegisterExternalAetherDef(RegisteredDefNames[i]);
            }

            var harmony = new Harmony("huginn.rwom.aetherappliances");
            harmony.PatchAll(typeof(AetherAppliancesStartup).Assembly);
        }
    }

    [HarmonyPatch(typeof(Building_WorkTable), nameof(Building_WorkTable.CurrentlyUsableForBills))]
    public static class Patch_WorkTable_CurrentlyUsableForBills
    {
        public static void Postfix(Building_WorkTable __instance, ref bool __result)
        {
            if (!__result) return;
            CompAetherConsumer aether = __instance?.GetComp<CompAetherConsumer>();
            if (aether != null && !aether.IsOperatingNow)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(Building_WorkTable), nameof(Building_WorkTable.UsableForBillsAfterFueling))]
    public static class Patch_WorkTable_UsableForBillsAfterFueling
    {
        public static void Postfix(Building_WorkTable __instance, ref bool __result)
        {
            if (!__result) return;
            CompAetherConsumer aether = __instance?.GetComp<CompAetherConsumer>();
            if (aether != null && !aether.IsOperatingNow)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValueUnfinalized))]
    public static class Patch_StatWorker_AetherWorkSpeed
    {
        public static void Postfix(StatDef ___stat, StatRequest req, ref float __result)
        {
            if (___stat != StatDefOf.WorkTableWorkSpeedFactor) return;
            if (req.Thing is not Building b) return;
            CompAetherConsumer aether = b.GetComp<CompAetherConsumer>();
            if (aether == null) return;
            if (aether.IsOperatingNow)
            {
                __result *= aether.CurrentEfficiency;
            }
        }
    }
}
