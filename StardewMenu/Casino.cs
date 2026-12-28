using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using StardewValley.Minigames;

namespace StardewMenu
{
    /// Casino de Qi, recreativas del salón y feria: monedas, partidas amañadas y vidas infinitas.
    internal static class Casino
    {
        private static ModConfig Cfg => ModEntry.Cfg;

        // ---- Trucos continuos ----

        public static void Tick()
        {
            if (!Game.Allowed || Game1.currentMinigame == null) return;
            try
            {
                switch (Game1.currentMinigame)
                {
                    case CalicoJack cj when Cfg.CasinoWin: RigCalicoJack(cj); break;
                    case AbigailGame ag when Cfg.ArcadeLives: if (ag.lives < 3) ag.lives = 3; break;
                    case MineCart mc when Cfg.ArcadeLives:
                        var lives = ModEntry.Instance.Helper.Reflection.GetField<int>(mc, "livesLeft", required: false);
                        if (lives != null && lives.GetValue() < 3) lives.SetValue(3);
                        break;
                }
            }
            catch (Exception e) { ModEntry.Log.Log($"casino: {e.Message}", StardewModdingAPI.LogLevel.Trace); }
        }

        /// Cartas = int[] { valor, estado }. Tú siempre sumas 21 y la banca nunca llega a 21.
        private static void RigCalicoJack(CalicoJack cj)
        {
            var player = cj.playerCards;
            if (player != null && player.Count >= 2)
            {
                int sum = player.Sum(c => c[0]);
                if (sum != 21)
                {
                    if (player.Count == 2) { player[0][0] = 10; player[1][0] = 11; }
                    else
                    {
                        int others = sum - player[^1][0];
                        player[^1][0] = Math.Clamp(21 - others, 1, 11);
                    }
                }
            }

            var dealer = cj.dealerCards;
            if (dealer != null && dealer.Count >= 2)
            {
                int sum = dealer.Sum(c => c[0]);
                if (sum == 21 && dealer[^1][0] > 1) dealer[^1][0] -= 1;
            }
        }

        /// Tragaperras: los tres rodillos paran en el mismo dibujo (premio seguro).
        internal static void SlotsPrefix(List<float> toSet)
        {
            if (!Cfg.CasinoWin || !Game.Allowed || toSet == null || toSet.Count == 0) return;
            for (int i = 1; i < toSet.Count; i++) toSet[i] = toSet[0];
        }

        // ---- Acciones ----

        public static string AddCoins(int n)
        {
            Game1.player.clubCoins += n;
            Game1.playSound("purchase");
            return $"+{n:N0} monedas Qi · tienes {Game1.player.clubCoins:N0}";
        }

        public static string AddGems(int n)
        {
            Game1.player.QiGems += n;
            Game1.playSound("purchase");
            return $"+{n} gemas Qi · tienes {Game1.player.QiGems}";
        }

        public static string GiveClubCard()
        {
            if (Game1.player.hasClubCard) return "ya tienes la tarjeta del club";
            Game1.player.hasClubCard = true;
            Game1.playSound("newArtifact");
            return "tarjeta del club conseguida: ya puedes entrar al casino";
        }

        public static string AddStars(int n)
        {
            Game1.player.festivalScore += n;
            Game1.playSound("coin");
            return $"+{n} estrellas de la feria · tienes {Game1.player.festivalScore}";
        }

        /// Abre un minijuego aquí mismo, sin ir al casino ni al salón.
        public static string Play(string which)
        {
            switch (which)
            {
                case "calico":
                    if (Game1.player.clubCoins < CalicoJack.bet) return $"necesitas al menos {CalicoJack.bet} monedas Qi";
                    Game1.currentMinigame = new CalicoJack();
                    return "calico jack";
                case "slots":
                    Game1.currentMinigame = new Slots();
                    return "tragaperras";
                case "prairie":
                    Game1.currentMinigame = new AbigailGame();
                    return "journey of the prairie king";
                case "kart":
                    Game1.currentMinigame = new MineCart(0, MineCart.progressMode);
                    return "junimo kart";
            }
            return "";
        }
    }
}
