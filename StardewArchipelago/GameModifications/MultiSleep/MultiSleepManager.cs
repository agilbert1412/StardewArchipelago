using HarmonyLib;
using KaitoKid.ArchipelagoUtilities.Net.Constants;
using KaitoKid.Utilities.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewArchipelago.Archipelago;
using StardewArchipelago.Archipelago.SlotData;
using StardewArchipelago.Archipelago.SlotData.SlotEnums;
using StardewArchipelago.Constants;
using StardewArchipelago.GameModifications.CodeInjections;
using StardewArchipelago.Locations.CodeInjections.Vanilla;
using StardewArchipelago.Locations.CodeInjections.Vanilla.Bundles;
using StardewArchipelago.Locations.Jojapocalypse;
using StardewArchipelago.Serialization;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using System;
using System.Collections.Generic;
using System.Linq;
using StardewArchipelago.Items.Traps;

namespace StardewArchipelago.GameModifications.MultiSleep
{
    public class MultiSleepManager
    {
        private static ILogger _logger;
        private static IModHelper _modHelper;
        private static StardewArchipelagoClient _archipelago;
        private static ArchipelagoStateDto _state;
        private static DebtManager _debtManager;
        private readonly Harmony _harmony;

        public static MultiSleepBehavior _currentMultiSleep;
        public static MultiSleepBehavior CurrentMultiSleep => _currentMultiSleep;
        private static bool _multiSleepEnabled = false;
        private static int _multiSleepPrice = 0;

        public MultiSleepManager(ILogger logger, IModHelper modHelper, StardewArchipelagoClient archipelago, Harmony harmony)
        {
            _logger = logger;
            _modHelper = modHelper;
            _archipelago = archipelago;
            _harmony = harmony;
            _currentMultiSleep = new DontMultiSleepBehavior();
        }

        public static bool IsCurrentlyMultisleeping()
        {
            return _multiSleepEnabled && _currentMultiSleep != null && _currentMultiSleep.ShouldKeepSleeping();
        }

        public static bool TryDoMultiSleepOnDayStarted()
        {
            if (!IsCurrentlyMultisleeping())
            {
                _currentMultiSleep = new DontMultiSleepBehavior();
                return false;
            }

            if (Game1.player.Money < _multiSleepPrice)
            {
                if (_currentMultiSleep.IsTrap() || Game1.player.hasOrWillReceiveMail(JojaConstants.MEMBERSHIP_MAIL))
                {
                    var loan = _multiSleepPrice - Game1.player.Money;
                    Game1.player.Money = 0;
                    _state.TrapsState.CurrentDebt += loan;
                    _debtManager.PrintMessageForMultisleepLoan(loan);
                    _currentMultiSleep.KeepSleeping();
                }
                else
                {
                    Game1.drawObjectDialogue($"Cannot afford to continue multisleeping. Cost: {_multiSleepPrice}g/day");
                    _currentMultiSleep = new DontMultiSleepBehavior();
                    return false;
                }
            }

            Game1.player.Money -= _multiSleepPrice;
            _currentMultiSleep.KeepSleeping();
            return true;
        }

        public void InjectMultiSleepOption(SlotData slotData, ArchipelagoStateDto state, DebtManager debtManager)
        {
            _state = state;
            _debtManager = debtManager;

            var performTouchActionParameters = new[] { typeof(string[]), typeof(Vector2) };
            _harmony.Patch(
                original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.performTouchAction), performTouchActionParameters),
                prefix: new HarmonyMethod(typeof(MultiSleepManager), nameof(PerformTouchAction_Sleep_Prefix))
            );

            _multiSleepEnabled = slotData.EnableMultiSleep;
            if (!_multiSleepEnabled)
            {
                return;
            }

            _multiSleepPrice = slotData.MultiSleepCostPerDay;

            _harmony.Patch(
                original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.answerDialogueAction)),
                prefix: new HarmonyMethod(typeof(MultiSleepManager), nameof(AnswerDialogueAction_SleepMany_Prefix))
            );
        }

        // public virtual void performTouchAction(string[] action, Vector2 playerStandingPosition)
        public static bool PerformTouchAction_Sleep_Prefix(GameLocation __instance, string[] action, Vector2 playerStandingPosition)
        {
            try
            {
                if (__instance is FarmHouse)
                {
                    ModEntry.Instance.State.HasFoundFarmhouseBed = true;
                }

                if (!_archipelago.SlotData.EnableMultiSleep)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                var actionStringFirstWord = action[0];

                if (Game1.eventUp || actionStringFirstWord != "Sleep" || Game1.newDay || !Game1.shouldTimePass() || !Game1.player.hasMoved || Game1.player.passedOut)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                var possibleResponses = new List<Response>();
                possibleResponses.Add(new Response("Yes", Game1.content.LoadString("Strings\\Lexicon:QuestionDialogue_Yes")).SetHotKey(Keys.Y));
                if (CurrentMultiSleep.ShouldPromptForMultisleep())
                {
                    possibleResponses.Add(new Response("Many", "Sleep for multiple days").SetHotKey(Keys.U));
                    possibleResponses.Add(new Response("Until", "Sleep until..."));
                }
                possibleResponses.Add(new Response("No", Game1.content.LoadString("Strings\\Lexicon:QuestionDialogue_No")).SetHotKey(Keys.Escape));

                __instance.createQuestionDialogue(Game1.content.LoadString("Strings\\Locations:FarmHouse_Bed_GoToSleep"), possibleResponses.ToArray(), "Sleep", null);
                return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(PerformTouchAction_Sleep_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }

        public static bool AnswerDialogueAction_SleepMany_Prefix(GameLocation __instance, string questionAndAnswer, string[] questionParams, ref bool __result)
        {
            try
            {
                if (questionAndAnswer == "Sleep_Many")
                {
                    ShowMultisleepDialogue(__instance);
                    __result = true;
                    return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                }
                if (questionAndAnswer == "Sleep_Until")
                {
                    ShowSleepUntilDialogue(__instance);
                    __result = true;
                    return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                }
                if (questionAndAnswer.StartsWith("SleepUntil_"))
                {
                    InitiateSleepUntil(__instance, questionAndAnswer.Split("_").Last());
                    __result = true;
                    return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                }

                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(AnswerDialogueAction_SleepMany_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }

        private static void ShowMultisleepDialogue(GameLocation __instance)
        {
            var multiSleepMessage =
                "How many days do you wish to sleep for?\n(Warning: Sleeping saves the game, this action cannot be undone)";
            Game1.activeClickableMenu = new MultiSleepSelectionMenu(multiSleepMessage, (value, price, who) => SleepMany(__instance, value), minValue: 1, maxValue: 224, defaultNumber: 7, price: _multiSleepPrice);
        }

        private static void ShowSleepUntilDialogue(GameLocation __instance)
        {
            var multiSleepMessage =
                "Sleep Until...\n(Warning: Sleeping saves the game, this action cannot be undone)";

            var possibleResponses = new List<Response>();
            if (Game1.season != Season.Winter)
            {
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.RAIN, "Rain"));
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.STORM, "Storm"));
                if (Game1.season == Season.Summer)
                {
                    possibleResponses.Add(new Response(MultiSleepUntilBehavior.GREEN_RAIN, "Green Rain"));
                }
            }
            if (_archipelago.HasReceivedItem("Fortune Teller"))
            {
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.GREAT_LUCK, "Great Luck"));
            }
            possibleResponses.Add(new Response(MultiSleepUntilBehavior.FESTIVAL, "Festival"));
            if (AnyVillagerBirthdayThisMonth())
            {
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.BIRTHDAY, "Birthday"));
            }
            if (TravelingMerchantInjections.HasAnyTravelingMerchantDay())
            {
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.TRAVELING_CART, "Traveling Cart"));
            }
            if (_archipelago.HasReceivedItem(APItem.BOOKSELLER_DAY))
            {
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.BOOKSELLER, "Bookseller"));
            }
            MultiSleepUntilBehavior.CheckAllCrops(out var anyNotReady, out var anyReady, out var allReady);
            if (!anyReady && anyNotReady)
            {
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.ANY_CROP_READY, "Any Crop Ready"));
            }
            if (anyNotReady)
            {
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.ALL_CROPS_READY, "All Crops Ready"));
            }
            possibleResponses.Add(new Response(MultiSleepUntilBehavior.END_OF_MONTH, "End of month"));
            if (ArchipelagoJunimoNoteMenu.HasLookedAtHibernationBundleToday)
            {
                possibleResponses.Add(new Response(MultiSleepUntilBehavior.HIBERNATE, "Hibernate"));
            }
            possibleResponses.Add(new Response("Cancel", "Nevermind").SetHotKey(Keys.Escape));

            __instance.createQuestionDialogue(multiSleepMessage, possibleResponses.ToArray(), "SleepUntil", null);
        }

        private static bool AnyVillagerBirthdayThisMonth()
        {
            if (!_archipelago.SlotData.StartWithout.HasFlag(StartWithout.Villagers))
            {
                return true;
            }

            foreach (var (character, characterData) in Game1.characterData)
            {
                if (characterData == null || !characterData.CanReceiveGifts)
                {
                    continue;
                }

                if (characterData.BirthSeason == null)
                {
                    continue;
                }

                if (characterData.BirthSeason == Game1.season && _archipelago.HasReceivedItem(VillagerExistenceInjections.GetArrivalItem(character)))
                {
                    return true;
                }
            }

            return false;
        }

        public static void InitiateSleepUntil(GameLocation instance, string untilKey)
        {
            switch (untilKey)
            {
                case MultiSleepUntilBehavior.RAIN:
                case MultiSleepUntilBehavior.STORM:
                case MultiSleepUntilBehavior.GREEN_RAIN:
                case MultiSleepUntilBehavior.GREAT_LUCK:
                case MultiSleepUntilBehavior.FESTIVAL:
                case MultiSleepUntilBehavior.BIRTHDAY:
                case MultiSleepUntilBehavior.TRAVELING_CART:
                case MultiSleepUntilBehavior.BOOKSELLER:
                case MultiSleepUntilBehavior.ANY_CROP_READY:
                case MultiSleepUntilBehavior.ALL_CROPS_READY:
                case MultiSleepUntilBehavior.HIBERNATE:
                    SetCurrentUntilBehavior(untilKey);
                    StartSleep(instance);
                    return;
                case MultiSleepUntilBehavior.END_OF_MONTH:
                    SleepMany(instance, 28 - Game1.dayOfMonth);
                    return;

                // case "Cancel":
                default:
                    _currentMultiSleep = new DontMultiSleepBehavior();
                    return;
            }
        }

        public static void SetCurrentUntilBehavior(string behaviorKey)
        {
            SetCurrentUntilBehavior(new MultiSleepUntilBehavior(behaviorKey));
        }

        public static void SetCurrentUntilBehavior(MultiSleepUntilBehavior behavior)
        {
            _currentMultiSleep = behavior;
        }

        public static void SleepMany(GameLocation instance, int numberOfDays)
        {
            var daysToSkip = numberOfDays - 1;
            SetDaysToSkip(daysToSkip, false);
            StartSleep(instance);
        }

        public static void SetDaysToSkip(int numDays, bool trap)
        {
            _currentMultiSleep = new MultiSleepDaysBehavior(numDays, trap);
        }

        private static void StartSleep(GameLocation instance)
        {
            var startSleepMethod = _modHelper.Reflection.GetMethod(instance, "startSleep");
            startSleepMethod.Invoke();
        }
    }
}
