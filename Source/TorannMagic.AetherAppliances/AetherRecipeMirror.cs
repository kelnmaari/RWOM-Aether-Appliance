using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace TorannMagic.AetherAppliances
{
    /// <summary>
    /// Mirrors recipes from vanilla production workbenches onto their Aether equivalents at startup
    /// (and once again after startup finishes) so mods that patch recipeUsers or ThingDef.recipes
    /// after RWOM-Aether-Appliance in load order — or target only FueledSmithy — still appear.
    /// </summary>
    public static class AetherRecipeMirror
    {
        public static readonly (string VanillaDefName, string AetherDefName)[] BenchPairs =
        {
            ("ElectricSmithy", "TM_AA_Smithy"),
            ("FueledSmithy", "TM_AA_Smithy"),
            ("ElectricStove", "TM_AA_Stove"),
            ("ElectricSmelter", "TM_AA_Smelter"),
            ("TableMachining", "TM_AA_MachiningTable"),
            ("ElectricCrematorium", "TM_AA_Crematorium"),
            ("BiofuelRefinery", "TM_AA_Refinery"),
            ("FabricationBench", "TM_AA_FabricationBench")
        };

        private static readonly FieldInfo AllRecipesCachedField = AccessTools.Field(typeof(ThingDef), "allRecipesCached");

        public static void MirrorAll()
        {
            int addedRecipeUsers = MirrorRecipes(
                DefDatabase<ThingDef>.AllDefsListForReading,
                DefDatabase<RecipeDef>.AllDefsListForReading,
                out int addedOnBuildings);

            if (addedRecipeUsers > 0 || addedOnBuildings > 0)
            {
                Log.Message($"[RWoM: Aether Appliances] Runtime recipe mirror added {addedRecipeUsers} recipeUser link(s) and {addedOnBuildings} building recipe(s).");
            }
        }

        public static int MirrorRecipes(
            IEnumerable<ThingDef> allThingDefs,
            IEnumerable<RecipeDef> allRecipeDefs,
            out int addedOnBuildings)
        {
            addedOnBuildings = 0;
            if (allThingDefs == null || allRecipeDefs == null)
                return 0;

            var byDefName = new Dictionary<string, ThingDef>();
            foreach (ThingDef td in allThingDefs)
            {
                if (td?.defName != null && !byDefName.ContainsKey(td.defName))
                    byDefName[td.defName] = td;
            }

            var sourceToTargets = new Dictionary<ThingDef, List<ThingDef>>();
            var dirtyTargets = new HashSet<ThingDef>();

            for (int i = 0; i < BenchPairs.Length; i++)
            {
                var (vanillaName, aetherName) = BenchPairs[i];
                if (!byDefName.TryGetValue(vanillaName, out ThingDef vanillaDef) ||
                    !byDefName.TryGetValue(aetherName, out ThingDef aetherDef))
                {
                    continue;
                }

                if (!sourceToTargets.TryGetValue(vanillaDef, out List<ThingDef> targets))
                {
                    targets = new List<ThingDef>(2);
                    sourceToTargets[vanillaDef] = targets;
                }
                if (!targets.Contains(aetherDef))
                    targets.Add(aetherDef);

                if (vanillaDef.recipes != null && vanillaDef.recipes.Count > 0)
                {
                    aetherDef.recipes ??= new List<RecipeDef>();
                    for (int r = 0; r < vanillaDef.recipes.Count; r++)
                    {
                        RecipeDef directRecipe = vanillaDef.recipes[r];
                        if (directRecipe != null && !aetherDef.recipes.Contains(directRecipe))
                        {
                            aetherDef.recipes.Add(directRecipe);
                            dirtyTargets.Add(aetherDef);
                            addedOnBuildings++;
                        }
                    }
                }
            }

            if (sourceToTargets.Count == 0)
                return 0;

            int addedRecipeUsers = 0;
            foreach (RecipeDef recipe in allRecipeDefs)
            {
                List<ThingDef> users = recipe?.recipeUsers;
                if (users == null || users.Count == 0)
                    continue;

                int originalCount = users.Count;
                for (int u = 0; u < originalCount; u++)
                {
                    ThingDef user = users[u];
                    if (user == null || !sourceToTargets.TryGetValue(user, out List<ThingDef> targets))
                        continue;

                    for (int t = 0; t < targets.Count; t++)
                    {
                        ThingDef target = targets[t];
                        if (!users.Contains(target))
                        {
                            users.Add(target);
                            dirtyTargets.Add(target);
                            addedRecipeUsers++;
                        }
                    }
                }
            }

            if (AllRecipesCachedField != null)
            {
                foreach (ThingDef target in dirtyTargets)
                {
                    AllRecipesCachedField.SetValue(target, null);
                }
            }

            return addedRecipeUsers;
        }
    }
}
