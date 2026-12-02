using System;
using HarmonyLib;
using KaitoKid.ArchipelagoUtilities.Net.Client;
using KaitoKid.ArchipelagoUtilities.Net.Constants;
using KaitoKid.Utilities.Interfaces;
using Microsoft.Xna.Framework;
using StardewArchipelago.Archipelago.ApworldData;
using StardewArchipelago.Extensions;
using StardewArchipelago.Locations.CodeInjections.Vanilla;
using StardewModdingAPI;
using StardewValley;
using Object = StardewValley.Object;

namespace StardewArchipelago.Locations.Jojapocalypse.Consequences
{
    internal class BooksanityConsequences
    {
        private static ILogger _logger;
        private static IModHelper _modHelper;
        private static ArchipelagoClient _archipelago;
        private static JojaLocationChecker _jojaLocationChecker;

        public static void Initialize(ILogger logger, IModHelper modHelper, ArchipelagoClient archipelago, JojaLocationChecker jojaLocationChecker)
        {
            _logger = logger;
            _modHelper = modHelper;
            _archipelago = archipelago;
            _jojaLocationChecker = jojaLocationChecker;
        }

        // private void readBook(GameLocation location)
        // We use high priority here to avoid other mod conflicts, and even higher priority to be faster than the actual Booksanity code
        [HarmonyPriority(Priority.VeryHigh + 5)]
        public static bool ReadBook_Booksanity_Prefix(Object __instance, GameLocation location)
        {
            try
            {
                var numberPurchased = _jojaLocationChecker.CountCheckedLocationsWithTag(LocationTag.BOOKSANITY); // 48 Locations total
                if (numberPurchased <= 0)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                // When bought all 48, about 8.5% chance to succeed at reading a book
                if (JojapocalypseConsequencesPatcher.RollConsequenceChance(0.05, numberPurchased, nameof(ReadBook_Booksanity_Prefix).GetHash(), __instance.QualifiedItemId.GetHash(), Game1.timeOfDay))
                {
                    BookInjections.PlayReadBookAnimation(__instance, location, "ow");

                    var reasons = new[]
                    {
                        "Woops, I accidentally ripped the pages",
                        "I'm way too tired to parse the words",
                        "It would be easier to ask JojAI to summarize this",
                        "Wall of text alert! Where's the TL;DR?",
                        "I'll wait for the movie adaptation",
                        "Reading gives me headaches",
                        "What am I, a nerd?",
                    };
                    var reason = reasons[Game1.random.Next(reasons.Length)];
                    Game1.chatBox.addMessage(reason, Color.Red);
                    return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                }


                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(ReadBook_Booksanity_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }
    }
}
