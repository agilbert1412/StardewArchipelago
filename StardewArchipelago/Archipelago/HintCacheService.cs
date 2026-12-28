using Archipelago.MultiClient.Net.Models;
using StardewArchipelago.Locations;
using StardewArchipelago.Logging;
using StardewModdingAPI;
using StardewValley;
using System;

namespace StardewArchipelago.Archipelago
{
    public static class HintCacheService
    {
        private static LogHandler _logger;
        private static IModHelper _modHelper;
        private static StardewArchipelagoClient _archipelago;
        private static Hint[] _activeHints;
        private static uint _dayLastRefreshedHints;
        private static DateTime _timeLastRefreshedHints;
        private const int MINUTES_BEFORE_REFRESH_HINTS = 10;

        public static void Initialize(LogHandler logger, IModHelper modHelper, StardewArchipelagoClient archipelago)
        {
            _logger = logger;
            _modHelper = modHelper;
            _archipelago = archipelago;
            RefreshHints();
        }

        public static Hint[] GetActiveDesiredHints()
        {
            if (Game1.stats.DaysPlayed != _dayLastRefreshedHints || (DateTime.Now - _timeLastRefreshedHints).TotalMinutes >= MINUTES_BEFORE_REFRESH_HINTS)
            {
                RefreshHints();
            }

            return _activeHints;
        }

        private static void RefreshHints()
        {
            _activeHints = _archipelago.GetMyActiveDesiredHints();
            _dayLastRefreshedHints = Game1.stats.DaysPlayed;
            _timeLastRefreshedHints = DateTime.Now;
        }
    }
}
