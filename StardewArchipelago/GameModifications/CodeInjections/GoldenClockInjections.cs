using System;
using Microsoft.Xna.Framework;
using KaitoKid.ArchipelagoUtilities.Net.Client;
using KaitoKid.ArchipelagoUtilities.Net.Constants;
using KaitoKid.Utilities.Interfaces;
using StardewValley;
using StardewValley.Buildings;

namespace StardewArchipelago.GameModifications.CodeInjections
{
    public static class GoldenClockInjections
    {
        private static ILogger _logger;
        private static ArchipelagoClient _archipelago;
        private static uint _lastDayGoldClockToggled;

        public static void Initialize(ILogger logger, ArchipelagoClient archipelago)
        {
            _logger = logger;
            _archipelago = archipelago;
            _lastDayGoldClockToggled = 0;
            var config = ModEntry.Instance.Config;
            if (config.GoldClockDebrisAlwaysAllowed())
            {
                Game1.netWorldState.Value.goldenClocksTurnedOff.Value = true;
            }
            else if (config.GoldClockDebrisAlwaysPrevented())
            {
                Game1.netWorldState.Value.goldenClocksTurnedOff.Value = false;
            }
        }

        // public virtual bool doAction(Vector2 tileLocation, Farmer who)
        public static bool DoAction_GoldenClockIncreaseTime_Prefix(Building __instance, Vector2 tileLocation, Farmer who, ref bool __result)
        {
            try
            {
                if (Game1.MasterPlayer != who ||
                    !__instance.buildingType.Value.Equals("Gold Clock") ||
                    __instance.isTilePassable(tileLocation))
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                var config = ModEntry.Instance.Config;
                if (config.GoldClockBehavior == GoldClockBehaviorPreference.Vanilla || 
                    (config.GoldClockBehavior == GoldClockBehaviorPreference.PromptOnceThenAdvanceTime && _lastDayGoldClockToggled != Game1.stats.DaysPlayed))
                {
                    _lastDayGoldClockToggled = Game1.stats.DaysPlayed;
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                if (config.GoldClockCanAdvanceTime())
                {
                    Game1.performTenMinuteClockUpdate();
                }

                return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(DoAction_GoldenClockIncreaseTime_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }
    }
}
