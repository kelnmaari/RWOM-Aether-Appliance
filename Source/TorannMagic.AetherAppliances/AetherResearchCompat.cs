using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TorannMagic.AetherAppliances
{
    public static class AetherResearchCompat
    {
        public const string VanillaHiTechBenchDefName = "HiTechResearchBench";
        public const string AetherHiTechBenchDefName = "TM_AA_HiTechResearchBench";
        public const string VanillaMultiAnalyzerDefName = "MultiAnalyzer";
        public const string AetherMultiAnalyzerDefName = "TM_AA_MultiAnalyzer";

        public static bool MatchesBench(ThingDef actual, ThingDef required)
        {
            if (actual == null) return false;
            if (actual == required) return true;
            return required != null
                && required.defName == VanillaHiTechBenchDefName
                && actual.defName == AetherHiTechBenchDefName;
        }

        public static bool MatchesFacility(ThingDef actual, ThingDef required)
        {
            if (actual == null) return false;
            if (actual == required) return true;
            return required != null
                && required.defName == VanillaMultiAnalyzerDefName
                && actual.defName == AetherMultiAnalyzerDefName;
        }

        public static bool BenchPowerReady(Building_ResearchBench bench)
        {
            if (bench == null) return false;
            CompAetherConsumer aether = bench.GetComp<CompAetherConsumer>();
            if (aether != null)
                return aether.IsOperatingNow;

            CompPowerTrader power = bench.GetComp<CompPowerTrader>();
            return power == null || power.PowerOn;
        }

        public static bool HasRequiredFacilities(Building_ResearchBench bench, List<ThingDef> requiredFacilities)
        {
            if (requiredFacilities == null || requiredFacilities.Count == 0)
                return true;

            CompAffectedByFacilities affected = bench.TryGetComp<CompAffectedByFacilities>();
            if (affected == null)
                return false;

            List<Thing> linked = affected.LinkedFacilitiesListForReading;
            for (int i = 0; i < requiredFacilities.Count; i++)
            {
                ThingDef req = requiredFacilities[i];
                bool found = false;
                for (int j = 0; j < linked.Count; j++)
                {
                    Thing fac = linked[j];
                    if (fac != null && MatchesFacility(fac.def, req) && affected.IsFacilityActive(fac))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                    return false;
            }
            return true;
        }

        public static bool CanUseBenchForProject(ResearchProjectDef project, Building_ResearchBench bench, bool ignoreResearchBenchPowerStatus)
        {
            if (project == null || bench?.def == null)
                return false;

            if (project.requiredResearchBuilding != null && !MatchesBench(bench.def, project.requiredResearchBuilding))
                return false;

            if (!ignoreResearchBenchPowerStatus && !BenchPowerReady(bench))
                return false;

            return HasRequiredFacilities(bench, project.requiredResearchFacilities);
        }

        public static bool ContainsMultiAnalyzer(List<ThingDef> requiredFacilities)
        {
            if (requiredFacilities == null) return false;
            for (int i = 0; i < requiredFacilities.Count; i++)
            {
                if (requiredFacilities[i]?.defName == VanillaMultiAnalyzerDefName)
                    return true;
            }
            return false;
        }

        public static float ScoreBench(Building_ResearchBench bench, List<ThingDef> requiredFacilities)
        {
            if (bench == null || requiredFacilities == null || requiredFacilities.Count == 0)
                return 0f;

            CompAffectedByFacilities affected = bench.GetComp<CompAffectedByFacilities>();
            if (affected == null)
                return 0f;

            List<Thing> linked = affected.LinkedFacilitiesListForReading;
            float score = 0f;
            for (int i = 0; i < requiredFacilities.Count; i++)
            {
                ThingDef req = requiredFacilities[i];
                bool linkedAny = false;
                bool activeAny = false;
                for (int j = 0; j < linked.Count; j++)
                {
                    Thing fac = linked[j];
                    if (fac == null || !MatchesFacility(fac.def, req))
                        continue;
                    linkedAny = true;
                    if (affected.IsFacilityActive(fac))
                    {
                        activeAny = true;
                        break;
                    }
                }
                if (activeAny) score += 1f;
                else if (linkedAny) score += 0.6f;
            }
            return score;
        }
    }

    [HarmonyPatch(typeof(ResearchProjectDef), nameof(ResearchProjectDef.CanBeResearchedAt))]
    public static class Patch_ResearchProjectDef_CanBeResearchedAt
    {
        public static void Postfix(ResearchProjectDef __instance, Building_ResearchBench bench, bool ignoreResearchBenchPowerStatus, ref bool __result)
        {
            if (__instance == null || bench?.def == null)
                return;

            // Unpressurized Aether benches must not satisfy basic research projects (requiredResearchBuilding == null).
            if (__result)
            {
                if (!ignoreResearchBenchPowerStatus && bench.def.defName == AetherResearchCompat.AetherHiTechBenchDefName)
                {
                    CompAetherConsumer aether = bench.GetComp<CompAetherConsumer>();
                    if (aether != null && !aether.IsOperatingNow)
                        __result = false;
                }
                return;
            }

            // Fast exit unless this involves TM_AA_HiTechResearchBench or a required MultiAnalyzer facility.
            bool isAetherBench = bench.def.defName == AetherResearchCompat.AetherHiTechBenchDefName;
            bool checksMultiAnalyzer = AetherResearchCompat.ContainsMultiAnalyzer(__instance.requiredResearchFacilities);
            if (!isAetherBench && !checksMultiAnalyzer)
                return;

            if (AetherResearchCompat.CanUseBenchForProject(__instance, bench, ignoreResearchBenchPowerStatus))
                __result = true;
        }
    }

    [HarmonyPatch(typeof(MainTabWindow_Research), "FindBenchFulfillingMostRequirements")]
    public static class Patch_MainTabWindow_Research_FindBench
    {
        public static void Postfix(ThingDef requiredResearchBench, List<ThingDef> requiredFacilities, ref Building_ResearchBench __result)
        {
            bool checksHiTech = requiredResearchBench?.defName == AetherResearchCompat.VanillaHiTechBenchDefName;
            bool checksAnalyzer = AetherResearchCompat.ContainsMultiAnalyzer(requiredFacilities);
            if (!checksHiTech && !checksAnalyzer)
                return;

            float bestScore = __result != null ? AetherResearchCompat.ScoreBench(__result, requiredFacilities) : -1f;
            List<Map> maps = Find.Maps;
            if (maps == null) return;

            for (int m = 0; m < maps.Count; m++)
            {
                List<Building> buildings = maps[m]?.listerBuildings?.allBuildingsColonist;
                if (buildings == null) continue;
                for (int b = 0; b < buildings.Count; b++)
                {
                    if (buildings[b] is not Building_ResearchBench candidate)
                        continue;
                    if (requiredResearchBench != null && !AetherResearchCompat.MatchesBench(candidate.def, requiredResearchBench))
                        continue;

                    float score = AetherResearchCompat.ScoreBench(candidate, requiredFacilities);
                    if (__result == null || score > bestScore)
                    {
                        __result = candidate;
                        bestScore = score;
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(MainTabWindow_Research), "DrawResearchBenchFacilityRequirement")]
    public static class Patch_MainTabWindow_Research_FacilityRequirement
    {
        public static bool Prefix(
            MainTabWindow_Research __instance,
            ThingDef requiredFacility,
            CompAffectedByFacilities bestMatchingBench,
            ResearchProjectDef project,
            ref Rect rect)
        {
            if (bestMatchingBench == null || requiredFacility?.defName != AetherResearchCompat.VanillaMultiAnalyzerDefName)
                return true;

            List<Thing> linked = bestMatchingBench.LinkedFacilitiesListForReading;
            Thing matchedLinked = null;
            Thing matchedActive = null;
            for (int i = 0; i < linked.Count; i++)
            {
                Thing fac = linked[i];
                if (fac?.def?.defName != AetherResearchCompat.AetherMultiAnalyzerDefName)
                    continue;
                matchedLinked ??= fac;
                if (bestMatchingBench.IsFacilityActive(fac))
                {
                    matchedActive = fac;
                    break;
                }
            }

            // If a vanilla MultiAnalyzer is present or no Aether one is linked, let vanilla draw it.
            for (int i = 0; i < linked.Count; i++)
            {
                if (linked[i]?.def == requiredFacility)
                {
                    if (bestMatchingBench.IsFacilityActive(linked[i]) || matchedActive == null)
                        return true;
                }
            }
            if (matchedLinked == null)
                return true;

            GUI.color = matchedActive != null
                ? Color.white
                : (project != null && project.IsFinished ? Color.gray : ColorLibrary.RedReadable);
            string text = requiredFacility.LabelCap;
            if (matchedActive == null)
                text += " (" + "InactiveFacility".Translate() + ")";
            rect.height = Text.CalcHeight(text, rect.width - 24f - 6f);
            Widgets.HyperlinkWithIcon(rect, new Dialog_InfoCard.Hyperlink(requiredFacility), text);
            GUI.color = Color.white;
            return false;
        }
    }
}
