using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace TorannMagic.AetherAppliances
{
    /// <summary>
    /// Optional compatibility with [KV] Save Storage, Outfit, Crafting, Drug, &amp; Operation Settings.
    /// Maps Aether workbenches onto the same saved bill preset folders as their vanilla counterparts.
    /// </summary>
    public static class AetherSaveStorageCompat
    {
        public static string MapBillGiverType(string defName) => defName switch
        {
            "TM_AA_Smithy" => "Smithy",
            "TM_AA_Stove" => "Stove",
            "TM_AA_Smelter" => "ElectricSmelter",
            "TM_AA_MachiningTable" => "TableMachining",
            "TM_AA_Crematorium" => "ElectricCrematorium",
            "TM_AA_Refinery" => "BiofuelRefinery",
            "TM_AA_FabricationBench" => "FabricationBench",
            _ => null
        };

        public static bool TryPatch(Harmony harmony)
        {
            if (harmony == null) return false;
            try
            {
                Type patchType = AccessTools.TypeByName("SaveStorageSettings.Patch_Building_GetGizmos");
                MethodInfo target = patchType == null ? null : AccessTools.Method(patchType, "GetTypeIBillGiver", new[] { typeof(string) });
                if (target == null) return false;

                MethodInfo postfix = AccessTools.Method(typeof(AetherSaveStorageCompat), nameof(GetTypeIBillGiverPostfix));
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning($"[RWoM Aether Appliances] Failed to apply SaveStorageSettings compatibility patch: {ex.Message}");
                return false;
            }
        }

        private static void GetTypeIBillGiverPostfix(string defName, ref string __result)
        {
            string mapped = MapBillGiverType(defName);
            if (mapped != null)
                __result = mapped;
        }
    }
}
