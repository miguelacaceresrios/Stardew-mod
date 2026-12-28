using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using StardewValley;

namespace StardewMenu
{
    /// Parches de Harmony: "atravesar paredes" anula las colisiones del jugador local.
    internal static class Patches
    {
        public static void Apply(string id)
        {
            var harmony = new Harmony(id);
            var prefix = new HarmonyMethod(typeof(Patches), nameof(NoclipPrefix));
            int n = 0;
            foreach (var type in typeof(GameLocation).Assembly.GetTypes().Where(t => typeof(GameLocation).IsAssignableFrom(t)))
            {
                foreach (var m in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != nameof(GameLocation.isCollidingPosition) || m.ReturnType != typeof(bool) || m.IsAbstract) continue;
                    if (!m.GetParameters().Any(p => p.Name == "character" && p.ParameterType == typeof(Character))) continue;
                    try { harmony.Patch(m, prefix: prefix); n++; }
                    catch (Exception e) { ModEntry.Log.Log($"No se pudo parchear {type.Name}.{m.Name}: {e.Message}", StardewModdingAPI.LogLevel.Trace); }
                }
            }
            ModEntry.Log.Log($"noclip: {n} métodos parcheados", StardewModdingAPI.LogLevel.Trace);

            var ach = AccessTools.Method(typeof(Game1), nameof(Game1.getAchievement));
            if (ach != null) harmony.Patch(ach, prefix: new HarmonyMethod(typeof(Patches), nameof(AchievementPrefix)));

            var slots = AccessTools.Method(typeof(StardewValley.Minigames.Slots), nameof(StardewValley.Minigames.Slots.setSlotResults));
            if (slots != null) harmony.Patch(slots, prefix: new HarmonyMethod(typeof(Casino), nameof(Casino.SlotsPrefix)));
            else ModEntry.Log.Log("No se encontró Slots.setSlotResults: las tragaperras no se amañarán", StardewModdingAPI.LogLevel.Warn);

            var area = AccessTools.Method(typeof(Tool), "tilesAffected");
            if (area != null) harmony.Patch(area, postfix: new HarmonyMethod(typeof(Patches), nameof(AreaPostfix)));
            else ModEntry.Log.Log("No se encontró Tool.tilesAffected: el modo área no funcionará", StardewModdingAPI.LogLevel.Warn);
        }

        /// Azada y regadera: el área afectada pasa a ser un cuadrado alrededor de la casilla.
        private static void AreaPostfix(Tool __instance, Microsoft.Xna.Framework.Vector2 tileLocation, Farmer who, ref System.Collections.Generic.List<Microsoft.Xna.Framework.Vector2> __result)
        {
            int r = (int)Math.Round(ModEntry.Cfg.ToolArea);
            if (r <= 0 || who == null || !ReferenceEquals(who, Game1.player) || !Game.Allowed) return;
            if (__instance is not StardewValley.Tools.Hoe && __instance is not StardewValley.Tools.WateringCan) return;
            var list = new System.Collections.Generic.List<Microsoft.Xna.Framework.Vector2>();
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                    list.Add(tileLocation + new Microsoft.Xna.Framework.Vector2(dx, dy));
            __result = list;
        }

        /// "bloquear logros con trucos": el juego no otorga logros mientras haya trucos activos (salvo desde el menú).
        private static bool AchievementPrefix()
        {
            if (!ModEntry.Cfg.BlockAchievements || Achievements.Granting || !ModEntry.Cfg.AnyCheatActive) return true;
            ModEntry.Log.Log("Logro bloqueado: hay trucos activos", StardewModdingAPI.LogLevel.Trace);
            return false;
        }

        private static bool NoclipPrefix(Character character, ref bool __result)
        {
            if (!ModEntry.Cfg.Noclip || character == null || !ReferenceEquals(character, Game1.player) || !Game.Allowed) return true;
            __result = false;
            return false;
        }
    }
}
