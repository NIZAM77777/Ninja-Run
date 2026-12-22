using System;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// Diamonds: what they cost and what they buy. Real payments (Google Play Billing) and rewarded adverts need the
    /// store accounts to exist first, so until they are connected this runs in TEST MODE: the screens and the flow are
    /// all there, no money moves and no advert plays, and the buttons say so. To go live, fill in Purchase and ShowAdvert
    /// below with the billing and advert calls and set Live to true; nothing else in the game needs to change.
    /// </summary>
    public static class Shop
    {
        public class Pack { public string id; public int diamonds; public string price; }

        /// <summary>Product ids as they must be created in the Play Console. Prices shown are placeholders until the store supplies real ones.</summary>
        public static readonly Pack[] Packs =
        {
            new Pack { id = "diamonds_80", diamonds = 80, price = "$0.99" },
            new Pack { id = "diamonds_500", diamonds = 500, price = "$4.99" },
            new Pack { id = "diamonds_1200", diamonds = 1200, price = "$9.99" },
        };

        public const int AdReward = 5, TradeCost = 10, TradeCoins = 1000, ReviveCost = 10, BossDiamonds = 5;

        /// <summary>False until billing and adverts are connected.</summary>
        public static bool Live { get { return false; } }

        /// <summary>Buy a pack. done(true) once the diamonds have been added.</summary>
        public static void Purchase(Pack pack, Action<bool> done)
        {
            // LIVE: start the Play Billing purchase for pack.id here and call Grant from its success callback.
            Grant(pack.diamonds);
            if (done != null) done(true);
        }

        /// <summary>Watch a rewarded advert. done(true) once it has been watched to the end and the reward added.</summary>
        public static void ShowAdvert(Action<bool> done)
        {
            // LIVE: show the rewarded advert here and call Grant(AdReward) from its "reward earned" callback.
            Grant(AdReward);
            if (done != null) done(true);
        }

        static void Grant(int diamonds)
        {
            Progress.AddDiamonds(diamonds);
            if (Hud.I != null) Hud.I.SetDiamonds(Progress.Diamonds);
        }

        /// <summary>Swap diamonds for coins.</summary>
        public static bool Trade()
        {
            if (!Progress.SpendDiamonds(TradeCost)) return false;
            Progress.AddCoins(TradeCoins); Progress.Save();
            if (Hud.I != null) { Hud.I.SetDiamonds(Progress.Diamonds); Hud.I.SetCoins(Progress.Coins); }
            return true;
        }
    }
}
