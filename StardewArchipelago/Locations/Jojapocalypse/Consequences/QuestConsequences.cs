using HarmonyLib;
using KaitoKid.ArchipelagoUtilities.Net;
using KaitoKid.ArchipelagoUtilities.Net.Client;
using KaitoKid.ArchipelagoUtilities.Net.Constants;
using KaitoKid.Utilities.Interfaces;
using Microsoft.Xna.Framework;
using StardewArchipelago.Archipelago.ApworldData;
using StardewArchipelago.Archipelago.SlotData.SlotEnums;
using StardewArchipelago.Constants.Vanilla;
using StardewArchipelago.Extensions;
using StardewArchipelago.Items;
using StardewArchipelago.Locations.CodeInjections.Vanilla;
using StardewArchipelago.Locations.CodeInjections.Vanilla.Quests;
using StardewArchipelago.Locations.Secrets;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Quests;
using System;
using Object = StardewValley.Object;

namespace StardewArchipelago.Locations.Jojapocalypse.Consequences
{
    internal class QuestConsequences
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

        // public virtual void questComplete()
        // We use high priority here to be faster than the actual Questsanity code
        [HarmonyPriority(Priority.VeryHigh + 5)]
        public static bool QuestComplete_SometimesRejected_Prefix(Quest __instance)
        {
            try
            {
                if (__instance.completed.Value)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                bool runOriginal;
                if (TryHandleHelpWantedQuestCompleteWithConsequence(__instance, out runOriginal))
                {
                    return runOriginal;
                }

                //if (StoryQuestInjections.TryHandleQuestComplete(__instance, out runOriginal))
                //{
                //    return runOriginal;
                //}
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(QuestComplete_SometimesRejected_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }

        public static bool TryHandleHelpWantedQuestCompleteWithConsequence(Quest quest, out bool runOriginal)
        {
            if (!quest.dailyQuest.Value)
            {
                runOriginal = MethodPrefix.RUN_ORIGINAL_METHOD;
                return false;
            }

            var numberPurchased = _jojaLocationChecker.CountCheckedLocationsWithTag(LocationTag.HELP_WANTED); // 56 Locations total
            if (numberPurchased <= 0)
            {
                runOriginal = MethodPrefix.RUN_ORIGINAL_METHOD;
                return true;
            }

            // When bought all 56, about 10% chance to succeed at reading a book
            if (JojapocalypseConsequencesPatcher.RollConsequenceChance(0.04, numberPurchased, nameof(TryHandleHelpWantedQuestCompleteWithConsequence).GetHash(), Game1.mine.mineLevel, quest.GetName().GetHash()))
            {
                string who = quest switch
                {
                    FishingQuest fishingQuest => fishingQuest.target.Value,
                    ItemDeliveryQuest itemDeliveryQuest => itemDeliveryQuest.target.Value,
                    ResourceCollectionQuest resourceCollectionQuest => resourceCollectionQuest.target.Value,
                    SlayMonsterQuest slayMonsterQuest => slayMonsterQuest.target.Value,
                    SocializeQuest socializeQuest => NPCNames.EMILY,
                    _ => null,
                };

                var reasons = new[]
                {
                    "Oh... if I knew it would be you, I wouldn't have asked for that...",
                    "I changed my mind.",
                    "Somebody else completed my request first.",
                };
                var reason = reasons[Game1.random.Next(reasons.Length)];

                var npc = Game1.getCharacterFromName(who);
                if (npc == null)
                {
                    runOriginal = MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                    return true;
                }

                npc.setNewDialogue("Data\\ExtraDialogue:Morris_PlayerSignedUp");
                Game1.drawDialogue(npc);

                quest.completed.Value = true;
                Game1.player.questLog.Remove(quest);
                // Game1.playSound("questcomplete"); // TODO: Find a better "bad" sound for this
                npc.doEmote(12);

                runOriginal = MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                return true;
            }



            runOriginal = MethodPrefix.RUN_ORIGINAL_METHOD;
            return true;
        }
    }
}
