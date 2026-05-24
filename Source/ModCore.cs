using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Verse;
using RimWorld;
using RimWorld.Planet;
using HarmonyLib;
using UnityEngine;

namespace RimWarCitiesPatch
{
    [StaticConstructorOnStartup]
    public static class ModCore
    {
        static ModCore()
        {
            var harmony = new Harmony("com.commander.rimwarcities");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            Log.Message("[Tactical Mod] Все системы в норме. Ошибки типов устранены.");
        }
    }

    // --- ПАТЧ ИКОНОК ---
    [HarmonyPatch(typeof(WorldObject), nameof(WorldObject.ExpandingIcon), MethodType.Getter)]
    public static class WorldObject_ExpandingIcon_Patch
    {
        public static void Postfix(WorldObject __instance, ref Texture2D __result)
        {
            if (!(__instance is Settlement settlement)) return;

            int points = MapGenerator_GenerateMap_Patch.GetRimWarPointsSafely(settlement);
            if (points < 1200) return;

            WorldObjectDef overrideDef = null;
            if (points >= 1200 && points < 3500)
                overrideDef = DefDatabase<WorldObjectDef>.GetNamedSilentFail("RC_City_Settlement");
            else if (points >= 3500)
                overrideDef = DefDatabase<WorldObjectDef>.GetNamedSilentFail("RC_Metropolis");

            if (overrideDef != null)
            {
                // Используем Traverse, чтобы достать текстуру напрямую, минуя ошибки компилятора
                var tex = Traverse.Create(overrideDef).Field("expandingIconTexture").GetValue<Texture2D>();
                if (tex != null)
                {
                    __result = tex;
                }
            }
        }
    }

    // --- ПАТЧ ГЕНЕРАЦИИ ---
    [HarmonyPatch(typeof(Verse.MapGenerator), nameof(Verse.MapGenerator.GenerateMap))]
    public static class MapGenerator_GenerateMap_Patch
    {
        [HarmonyPriority(Priority.Last)]
        public static void Prefix(MapParent parent, ref MapGeneratorDef mapGenerator)
        {
            if (parent == null) return;
            int points = GetRimWarPointsSafely(parent);
            if (points < 0) return;

            bool isAbandoned = parent.Faction == null || parent.Faction.defeated;
            MapGeneratorDef newGenDef = null;

            if (points < 1200)
                newGenDef = parent.MapGeneratorDef ?? DefDatabase<MapGeneratorDef>.GetNamedSilentFail("Settlement");
            else if (points >= 1200 && points < 3500)
                newGenDef = DefDatabase<MapGeneratorDef>.GetNamedSilentFail(isAbandoned ? "RC_AbandonedCity" : "RC_City_Settlement");
            else if (points >= 3500)
                newGenDef = DefDatabase<MapGeneratorDef>.GetNamedSilentFail(isAbandoned ? "RC_AbandonedMetropolis" : "RC_Metropolis");

            if (newGenDef != null) mapGenerator = newGenDef;
        }

        public static int GetRimWarPointsSafely(WorldObject obj)
        {
            if (obj == null || obj.AllComps == null) return -1;
            foreach (var comp in obj.AllComps)
            {
                Type type = comp.GetType();
                if (type.Name.Contains("SettlementData") || type.Name.Contains("RimWarSettlementComp"))
                {
                    var field = type.GetField("RimWarPoints", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                             ?? type.GetField("points", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (field != null)
                    {
                        object val = field.GetValue(comp);
                        return val != null ? Convert.ToInt32(val) : -1;
                    }
                }
            }
            return -1;
        }
    }
}