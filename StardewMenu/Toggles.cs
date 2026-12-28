using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewMenu
{
    /// Registro de todos los interruptores del menú: permite fijarlos en "inicio", buscarlos y aplicar perfiles.
    /// (Generado a partir de las pestañas; para añadir uno nuevo, añádelo aquí y usa Sw("Id") en su pestaña.)
    internal sealed class Toggle
    {
        public readonly string Id, Label, Hint, Tab;
        public readonly bool IsCheat;
        public readonly Func<bool> Get;
        public readonly Action<bool> Set;

        public Toggle(string id, string label, string hint, string tab, bool isCheat, Func<bool> get, Action<bool> set)
        {
            Id = id; Label = label; Hint = hint; Tab = tab; IsCheat = isCheat; Get = get; Set = set;
        }
    }

    internal static class Toggles
    {
        private static ModConfig C => ModEntry.Cfg;

        public static readonly Toggle[] All =
        {
            new Toggle("GodMode", "modo dios", "sin daño · vida y energía siempre llenas", "jugador", true, () => C.GodMode, v => C.GodMode = v),
            new Toggle("InfiniteStamina", "energía infinita", "usa herramientas sin cansarte", "jugador", true, () => C.InfiniteStamina, v => C.InfiniteStamina = v),
            new Toggle("Noclip", "atravesar paredes", "camina sobre agua, muros y objetos", "jugador", true, () => C.Noclip, v => C.Noclip = v),
            new Toggle("ClearStones", "piedras", null, "herramientas", false, () => C.ClearStones, v => C.ClearStones = v),
            new Toggle("ClearWeeds", "malas hierbas y ramas", null, "herramientas", false, () => C.ClearWeeds, v => C.ClearWeeds = v),
            new Toggle("ClearStumps", "tocones, troncos y rocas grandes", null, "herramientas", false, () => C.ClearStumps, v => C.ClearStumps = v),
            new Toggle("ClearTrees", "árboles", "también los que plantaste · frutales y árboles con grifo no se tocan", "herramientas", false, () => C.ClearTrees, v => C.ClearTrees = v),
            new Toggle("ClearGrass", "hierba", "ojo: es la comida de los animales", "herramientas", false, () => C.ClearGrass, v => C.ClearGrass = v),
            new Toggle("InfiniteWater", "regadera infinita", "nunca se vacía · ideal con el modo área", "herramientas", true, () => C.InfiniteWater, v => C.InfiniteWater = v),
            new Toggle("AutoWater", "riego automático", "riega todos los cultivos al empezar cada día", "granja", true, () => C.AutoWater, v => C.AutoWater = v),
            new Toggle("AutoHarvest", "cosecha automática", "cosecha y recoge lo que esté listo a tu alrededor", "granja", true, () => C.AutoHarvest, v => C.AutoHarvest = v),
            new Toggle("InstantMachines", "máquinas instantáneas", "barriles, toneles, hornos, colmenas… terminan al momento", "granja", true, () => C.InstantMachines, v => C.InstantMachines = v),
            new Toggle("AutoFish", "auto-pesca", "caña en la mano, mirando al agua · lanza, engancha, saca y repite", "pesca", true, () => C.AutoFish, v => C.AutoFish = v),
            new Toggle("InstantBite", "picada instantánea", "el pez muerde en cuanto cae el anzuelo", "pesca", true, () => C.InstantBite, v => C.InstantBite = v),
            new Toggle("InstantCatch", "captura instantánea", "el minijuego termina nada más empezar", "pesca", true, () => C.InstantCatch, v => C.InstantCatch = v),
            new Toggle("AlwaysPerfect", "siempre perfecto", "la barra sigue al pez sola · captura perfecta", "pesca", true, () => C.AlwaysPerfect, v => C.AlwaysPerfect = v),
            new Toggle("AlwaysTreasure", "cofre asegurado", "si aparece un tesoro, es tuyo", "pesca", true, () => C.AlwaysTreasure, v => C.AlwaysTreasure = v),
            new Toggle("AutoLadder", "escalera al entrar", "cada piso nuevo aparece con una escalera junto a ti", "minas", true, () => C.AutoLadder, v => C.AutoLadder = v),
            new Toggle("OneHitKill", "matar de un golpe", "cualquier golpe acaba con el monstruo", "minas", true, () => C.OneHitKill, v => C.OneHitKill = v),
            new Toggle("KillAura", "kill aura", "mata sola a los monstruos que se acercan", "minas", true, () => C.KillAura, v => C.KillAura = v),
            new Toggle("FreezeTime", "congelar el reloj", "el día no avanza", "mundo", true, () => C.FreezeTime, v => C.FreezeTime = v),
            new Toggle("CasinoWin", "ganar siempre en el casino", "en calico jack sumas 21 y la banca nunca llega; las tragaperras siempre dan premio", "casino", true, () => C.CasinoWin, v => C.CasinoWin = v),
            new Toggle("ArcadeLives", "vidas infinitas en las recreativas", "journey of the prairie king y junimo kart nunca bajan de 3 vidas", "casino", true, () => C.ArcadeLives, v => C.ArcadeLives = v),
            new Toggle("MaxLuck", "suerte máxima", "los espíritus siempre están muy contentos", "mundo", true, () => C.MaxLuck, v => C.MaxLuck = v),
            new Toggle("Radar", "activar radar", "marca cosas del lugar actual · flecha en el borde si están fuera de la vista", "radar", true, () => C.Radar, v => C.Radar = v),
            new Toggle("RadarArtifacts", "artefactos y semillas", "los gusanitos del suelo: cava con la azada", "radar", false, () => C.RadarArtifacts, v => C.RadarArtifacts = v),
            new Toggle("RadarForage", "recolectables", "lo que puedes recoger del suelo", "radar", false, () => C.RadarForage, v => C.RadarForage = v),
            new Toggle("RadarOres", "minerales y gemas", "vetas de cobre, hierro, oro, iridio, gemas, geodas…", "radar", false, () => C.RadarOres, v => C.RadarOres = v),
            new Toggle("RadarLadders", "escaleras y pozos", "en la mina, una vez descubiertos", "radar", false, () => C.RadarLadders, v => C.RadarLadders = v),
            new Toggle("RadarMonsters", "monstruos", "con su vida", "radar", false, () => C.RadarMonsters, v => C.RadarMonsters = v),
            new Toggle("RadarNpcs", "vecinos", "los de tu misma zona · para ir a por cualquiera: amigos → ir", "radar", false, () => C.RadarNpcs, v => C.RadarNpcs = v),
            new Toggle("RadarSpecial", "especiales", "punto de bateo, burbujas de peces, musgo", "radar", false, () => C.RadarSpecial, v => C.RadarSpecial = v),
            new Toggle("RadarLabels", "mostrar nombres", null, "radar", false, () => C.RadarLabels, v => C.RadarLabels = v),
            new Toggle("RadarOffscreen", "flechas en el borde", "las 8 más cercanas fuera de la pantalla", "radar", false, () => C.RadarOffscreen, v => C.RadarOffscreen = v),
            new Toggle("BlockAchievements", "bloquear logros con trucos activos", "el juego no da logros mientras haya trucos activos · los del menú sí", "logros", false, () => C.BlockAchievements, v => C.BlockAchievements = v),
            new Toggle("BoldText", "texto en negrita", "más legible sobre fondos claros", "visual", false, () => C.BoldText, v => C.BoldText = v),
            new Toggle("ShowHud", "módulos activos en pantalla", "arriba a la izquierda, mientras juegas", "visual", false, () => C.ShowHud, v => C.ShowHud = v),
            new Toggle("HudCompact", "hud compacto", "todos en un recuadro, separados por puntos", "visual", false, () => C.HudCompact, v => C.HudCompact = v),
        };

        private static readonly Dictionary<string, Toggle> ById = All.ToDictionary(t => t.Id);
        public static Toggle Get(string id) => ById.TryGetValue(id, out var t) ? t : null;

        // ---------------- perfiles ----------------
        public static readonly (string name, string desc, string[] on)[] BuiltIn =
        {
            ("todo apagado", "desactiva todos los trucos", new string[0]),
            ("granja relajada", "energía y regadera infinitas, riego y cosecha automáticos, máquinas instantáneas",
                new[] { "InfiniteStamina", "InfiniteWater", "AutoWater", "AutoHarvest", "InstantMachines" }),
            ("minería", "modo dios, escalera al entrar, matar de un golpe y radar",
                new[] { "GodMode", "AutoLadder", "OneHitKill", "Radar" }),
            ("pesca", "auto-pesca, picada instantánea, pesca perfecta y cofre asegurado",
                new[] { "AutoFish", "InstantBite", "AlwaysPerfect", "AlwaysTreasure" }),
        };

        /// Activa exactamente los trucos indicados y apaga el resto.
        public static int Apply(IEnumerable<string> on)
        {
            var set = new HashSet<string>(on);
            int changed = 0;
            foreach (var t in All.Where(t => t.IsCheat))
            {
                bool want = set.Contains(t.Id);
                if (t.Get() != want) { t.Set(want); changed++; }
            }
            ModEntry.SaveConfig();
            return changed;
        }

        public static List<string> CurrentOn() => All.Where(t => t.IsCheat && t.Get()).Select(t => t.Id).ToList();
    }
}
