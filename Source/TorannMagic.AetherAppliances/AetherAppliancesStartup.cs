using HarmonyLib;
using RimWorld;
using TorannMagic.AetherFlow;
using Verse;

namespace TorannMagic.AetherAppliances
{
    public sealed class AetherAppliancesMod : Mod
    {
        public AetherAppliancesMod(ModContentPack content) : base(content)
        {
        }
    }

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
            "TM_AA_Generator",
            "TM_AA_FabricationBench",
            "TM_AA_HiTechResearchBench",
            "TM_AA_MultiAnalyzer",
            "TM_AA_ShipLandingBeacon",
            "TM_AA_PonderingOrb",
            "TM_AA_GroundPenetratingScanner",
            "TM_AA_LongRangeMineralScanner",
            "TM_AA_DeepDrill"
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
            AetherSaveStorageCompat.TryPatch(harmony);
            AetherRecipeMirror.MirrorAll();
            LongEventHandler.ExecuteWhenFinished(AetherRecipeMirror.MirrorAll);
        }
    }

    [HarmonyPatch(typeof(CompTempControl), nameof(CompTempControl.CompInspectStringExtra))]
    public static class Patch_CompTempControl_TrimWhitespace
    {
        public static void Postfix(CompTempControl __instance, ref string __result)
        {
            if (__instance?.parent is Building_AetherCooler || __instance?.parent is Building_AetherHeater)
            {
                if (!string.IsNullOrEmpty(__result))
                    __result = __result.TrimEnd();
            }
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

    [HarmonyPatch(typeof(CompFacility), "get_CanBeActive")]
    public static class Patch_CompFacility_AetherActive
    {
        public static void Postfix(CompFacility __instance, ref bool __result)
        {
            CompAetherConsumer aether = __instance?.parent?.GetComp<CompAetherConsumer>();
            if (aether != null && !aether.IsOperatingNow)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(CompShipLandingBeacon), "get_Active")]
    public static class Patch_CompShipLandingBeacon_AetherActive
    {
        public static void Postfix(CompShipLandingBeacon __instance, ref bool __result)
        {
            CompAetherConsumer aether = __instance?.parent?.GetComp<CompAetherConsumer>();
            if (aether != null)
                __result = aether.IsOperatingNow;
        }
    }

    [HarmonyPatch(typeof(CompScanner), "get_CanUseNow")]
    public static class Patch_CompScanner_AetherCanUseNow
    {
        public static void Postfix(CompScanner __instance, ref AcceptanceReport __result)
        {
            if (!__result.Accepted) return;
            CompAetherConsumer aether = __instance?.parent?.GetComp<CompAetherConsumer>();
            if (aether != null && !aether.IsOperatingNow)
                __result = new AcceptanceReport("TM_AA_Status_Unpressurized".TranslateSimple());
        }
    }

    [HarmonyPatch(typeof(CompScanner), nameof(CompScanner.Used))]
    public static class Patch_CompScanner_AetherUsed
    {
        public static void Postfix(CompScanner __instance)
        {
            __instance?.parent?.GetComp<CompAetherConsumer>()?.NotifyUsedThisTick();
        }
    }

    [HarmonyPatch(typeof(CompDeepDrill), nameof(CompDeepDrill.CanDrillNow))]
    public static class Patch_CompDeepDrill_AetherCanDrillNow
    {
        public static void Postfix(CompDeepDrill __instance, ref bool __result)
        {
            if (!__result) return;
            CompAetherConsumer aether = __instance?.parent?.GetComp<CompAetherConsumer>();
            if (aether != null && !aether.IsOperatingNow)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(CompDeepDrill), nameof(CompDeepDrill.UsedLastTick))]
    public static class Patch_CompDeepDrill_AetherUsedLastTick
    {
        public static void Postfix(CompDeepDrill __instance, ref bool __result)
        {
            if (__result)
                __instance?.parent?.GetComp<CompAetherConsumer>()?.NotifyUsedThisTick();
        }
    }

    [HarmonyPatch(typeof(WorkGiver_Researcher), nameof(WorkGiver_Researcher.HasJobOnThing))]
    public static class Patch_WorkGiver_Researcher_AetherPower
    {
        public static void Postfix(Thing t, ref bool __result)
        {
            if (!__result || t == null) return;
            CompAetherConsumer aether = t.TryGetComp<CompAetherConsumer>();
            if (aether != null && !aether.IsOperatingNow)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(JoyGiver_WatchBuilding), "CanInteractWith")]
    public static class Patch_JoyGiver_WatchBuilding_AetherOrb
    {
        public static void Postfix(Thing t, ref bool __result)
        {
            if (!__result || t == null) return;
            CompAetherConsumer aether = t.TryGetComp<CompAetherConsumer>();
            if (aether != null && !aether.IsOperatingNow)
                __result = false;
        }
    }
}
