using Archipelago.MultiClient.Net.MessageLog.Parts;
using HarmonyLib;
using KaitoKid.Utilities.Interfaces;
using Microsoft.Xna.Framework;
using StardewArchipelago.Archipelago.Gifting;
using StardewArchipelago.GameModifications;
using StardewArchipelago.GameModifications.CodeInjections;
using StardewArchipelago.GameModifications.MultiSleep;
using StardewArchipelago.Goals;
using StardewArchipelago.Items.Traps;
using StardewArchipelago.Locations.CodeInjections.Vanilla;
using StardewArchipelago.Locations.CodeInjections.Vanilla.Arcade;
using StardewArchipelago.Locations.CodeInjections.Vanilla.Relationship;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Menus;
using System;
using System.Collections.Generic;
using System.Linq;

#if TILESANITY
using StardewArchipelago.Archipelago.SlotData.SlotEnums;
#endif

namespace StardewArchipelago.Archipelago
{
    public class ChatForwarder
    {
        public const string COMMAND_PREFIX = "!!";

        private static ILogger _logger;
        private static IModHelper _helper;
        private static StardewArchipelagoClient _archipelago;
        private readonly Harmony _harmony;
        private static IGiftHandler _giftHandler;
        private static GoalManager _goalManager;
        private static TileSanityManager _tileSanityManager;
        private static TrapExecutor _trapExecutor;
        private static BankHandler _bankHandler;
        private static HintHelper _hintHelper;
        private static PlayerUnstucker _playerUnstucker;
        private static PlayerSleeper _playerSleeper;

        private static string _lastCommand;
        private static string _bankruptcyConfirmationPassword = string.Empty;

        public ChatForwarder(ILogger logger, IMonitor monitor, IModHelper helper, Harmony harmony, StardewArchipelagoClient archipelago, IGiftHandler giftHandler, GoalManager goalManager, TrapExecutor trapExecutor,
            TileSanityManager tileSanityManager, BankHandler bank, HintHelper hintHelper)
        {
            _logger = logger;
            _helper = helper;
            _harmony = harmony;
            _archipelago = archipelago;
            _giftHandler = giftHandler;
            _goalManager = goalManager;
            _tileSanityManager = tileSanityManager;
            _trapExecutor = trapExecutor;
            _playerUnstucker = new PlayerUnstucker(trapExecutor.TileChooser);
            _playerSleeper = new PlayerSleeper(_logger);
            _bankHandler = bank;
            _hintHelper = hintHelper;
            _lastCommand = null;
        }

        public void ListenToChatMessages()
        {
            _harmony.Patch(
                original: AccessTools.Method(typeof(ChatBox), nameof(ChatBox.receiveChatMessage)),
                postfix: new HarmonyMethod(typeof(ChatForwarder), nameof(ReceiveChatMessage_ForwardToAp_PostFix))
            );
        }

        public static void ReceiveChatMessage_ForwardToAp_PostFix(ChatBox __instance, long sourceFarmer, int chatKind, LocalizedContentManager.LanguageCode language, string message)
        {
            try
            {
                if (sourceFarmer == 0 || chatKind != 0)
                {
                    return;
                }

                if (TryHandleCommand(message))
                {
                    return;
                }

                var messagesField = _helper.Reflection.GetField<List<ChatMessage>>(__instance, "messages");
                var messages = messagesField.GetValue();
                messages.RemoveAt(messages.Count - 1);
                _archipelago.SendMessage(message);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(ReceiveChatMessage_ForwardToAp_PostFix)}:\n{ex}");
            }
        }

        private static bool TryHandleCommand(string message)
        {
            var messageLower = message.ToLower();
            if (HandleHintBundleCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (string.IsNullOrWhiteSpace(message) || !message.StartsWith(COMMAND_PREFIX))
            {
                return false;
            }

            if (HandleReCommand(messageLower))
            {
                return true;
            }

            if (HandleGoalCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleVanillaGoalCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleExperienceCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleFriendshipCommand(message))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleArcadeReleaseCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleLoanCommand(message))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleBankruptCommand(message))
            {
                _lastCommand = message;
                return true;
            }

            if (_giftHandler.HandleGiftItemCommand(message))
            {
                _lastCommand = message;
                return true;
            }

            if (_bankHandler.HandleBankCommand(message))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleHideEmptyLettersCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleOverrideSpriteRandomizerCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleUnstuckCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleSleepCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleMailCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleSyncCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandlePrankCommand(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (_tileSanityManager.HandleTilesanityCommands(messageLower))
            {
                _lastCommand = message;
                return true;
            }

            if (HandleHelpCommand(messageLower))
            {
                return true;
            }

            if (message.StartsWith(COMMAND_PREFIX))
            {
                Game1.chatBox?.addMessage($"Unrecognized command. Use {COMMAND_PREFIX}help for a list of commands", Color.Gold);
                _logger.LogError($"Unrecognized chat command. Use {COMMAND_PREFIX}help in chat for a list of commands");
                return true;
            }

            return false;
        }

        private static bool HandleReCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}re" && message != $"{COMMAND_PREFIX}!" && message != $"{COMMAND_PREFIX}redo")
            {
                return false;
            }


            return TryHandleCommand(_lastCommand);
        }

        private static bool HandleGoalCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}goal")
            {
                return false;
            }

            var goal = GoalCodeInjection.GetGoalString();
            var goalMessage = $"Your Goal is: {goal}";
            Game1.chatBox?.addMessage(goalMessage, Color.Gold);
            return true;
        }

        private static bool HandleVanillaGoalCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}vanilla_goal")
            {
                return false;
            }

            var goal = GoalCodeInjection.GetGoalString();
            var goalMessage = $"Checking the vanilla completion criteria for goal: {goal}";
            Game1.chatBox?.addMessage(goalMessage, Color.Gold);
            _goalManager.CheckGoalCompletion(true);
            return true;
        }

        private static bool HandleExperienceCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}experience" && message != $"{COMMAND_PREFIX}xp")
            {
                return false;
            }

            var skillsExperiences = SkillInjections.GetArchipelagoExperienceForPrinting();
            foreach (var skill in skillsExperiences)
            {
                Game1.chatBox?.addMessage(skill, Color.Gold);
            }

            return true;
        }

        private static bool HandleFriendshipCommand(string message)
        {
            var friendshipPrefix = $"{COMMAND_PREFIX}friendship";
            if (message.Trim() == friendshipPrefix)
            {
                Game1.chatBox?.addMessage($"Specify a character to check your friendship with. For example, `!!friendship Robin`", Color.Gold);
                return true;
            }

            friendshipPrefix += " ";
            if (!message.StartsWith(friendshipPrefix))
            {
                return false;
            }

            var remainder = message.Substring(friendshipPrefix.Length);
            var name = CorrectName(remainder);
            var state = FriendshipInjections.GetArchipelagoFriendshipPointsForPrinting(name);
            Game1.chatBox?.addMessage(state, Color.Gold);

            return true;
        }

        private static string CorrectName(string enteredName)
        {
            var loweredName = enteredName.ToLower().Replace(" ", "");
            var loweredPetName = Game1.player.getPetName().ToLower().Replace(" ", "");
            if (loweredName == loweredPetName)
            {
                return Game1.player.getPetName();
            }
            switch (loweredName)
            {
                case "pet":
                case "cat":
                case "dog":
                    return Game1.player.getPetName();
                case "rasmodius":
                    return "Wizard";
                case "milf":
                    return "Robin";
                case "hobo":
                    return "Linus";
                case "josh":
                case "himbo":
                    return "Alex";
                case "bimbo":
                    return "Haley";
                case "bestgirl":
                    return "Abigail";
                case "gilf":
                    return "Evelyn";
                case "boomer":
                    return "George";
                case "nerd":
                    return "Maru";
                case "emo":
                    return "Sebastian";
                case "chicken":
                    return "Harvey";
                default:
                    return Utility.capitalizeFirstLetter(enteredName);
            }
        }

        private static bool HandleMailCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}mail" && message != $"{COMMAND_PREFIX}mailbox")
            {
                return false;
            }

            MailboxHelper.TryGetNextMail();
            return true;
        }

        private static bool HandleHintBundleCommand(string message)
        {
            var bundleLocation = "Hint Bundle";
            if (message != $"!hint_location {bundleLocation}".ToLower())
            {
                return false;
            }

            var session = _archipelago.GetSession();
            if (HintHelper.TryGetCurrentHintCost(session, out var hintCost))
            {
                var hintCostPercentage = ((double)hintCost / (double)session.Locations.AllLocations.Count) * 100;
                var canAffordHint = HintHelper.CanAffordHint(session);
                var hintsAreExpensive = hintCostPercentage >= 10;
                var hintsAreFairButCantAfford = hintCostPercentage >= 5 && !canAffordHint;
                var currentProgress = (double)session.Locations.AllLocationsChecked.Count / (double)session.Locations.AllLocations.Count;
                var cantAffordAndAlreadyMidGame = !canAffordHint && currentProgress >= 0.5;
                var alreadyLateGame = currentProgress >= 0.75;
                var hintsAreFree = hintCostPercentage <= 0;
                if (hintsAreFree)
                {
                    return false;
                }

                if (hintsAreExpensive || hintsAreFairButCantAfford || cantAffordAndAlreadyMidGame || alreadyLateGame)
                {
                    _archipelago.ScoutHintStardewLocation(bundleLocation);
                    return false;
                }
            }

            return false;
        }

        private static bool HandleLoanCommand(string message)
        {
            var loanPrefix = $"{COMMAND_PREFIX}loan";
            if (!message.StartsWith(loanPrefix))
            {
                return false;
            }

            var loanAmountText = message.Substring(loanPrefix.Length).Trim();
            var approvedLoanAmount = _trapExecutor.DebtManager.GetCurrentApprovedLoanAmount();

            if (approvedLoanAmount <= 0)
            {
                Game1.chatBox?.addMessage($"You do not currently qualify for a loan. You are welcome to apply again once your credit score has improved.", DebtManager.JOJA_COLOR);
            }

            if (!int.TryParse(loanAmountText, out var loanAmount) || loanAmount <= 0)
            {
                Game1.chatBox?.addMessage($"Please specify the desired amount of your loan. You are approved for up to {approvedLoanAmount}g", DebtManager.JOJA_COLOR);
                return true;
            }

            loanAmount = Math.Max(1, Math.Min(approvedLoanAmount, loanAmount));
            _trapExecutor.DebtManager.TakeOutLoan(loanAmount);
            return true;
        }

        private static bool HandleBankruptCommand(string message)
        {
            var bankruptPrefix = $"{COMMAND_PREFIX}bankruptcy";
            if (!message.StartsWith(bankruptPrefix))
            {
                return false;
            }

            if (message == bankruptPrefix)
            {
                _bankruptcyConfirmationPassword = GenerateBankruptcyPassword();
                Game1.chatBox?.addMessage("Are you sure you want to surrender all your assets to void your debts and declare bankruptcy?", DebtManager.JOJA_COLOR);
                Game1.chatBox?.addMessage($"Use `{bankruptPrefix} {_bankruptcyConfirmationPassword}` to confirm", DebtManager.JOJA_COLOR);
                return true;
            }
            if (string.IsNullOrWhiteSpace(_bankruptcyConfirmationPassword))
            {
                Game1.chatBox?.addMessage($"Bankruptcy password is not recognized. run {bankruptPrefix} to generate a new password", DebtManager.JOJA_COLOR);
                return true;
            }

            var expectedMessage = $"{bankruptPrefix} {_bankruptcyConfirmationPassword}";
            if (message == expectedMessage)
            {
                PerformBankruptcy();
                _bankruptcyConfirmationPassword = string.Empty;
            }
            else
            {
                Game1.chatBox?.addMessage($"Bankruptcy password is not recognized. run {bankruptPrefix} to generate a new password", DebtManager.JOJA_COLOR);
            }
            return true;
        }

        private static string GenerateBankruptcyPassword()
        {
            var chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            const int length = 5;
            var password = "";
            var random = new Random();
            for (var i = 0; i < length; i++)
            {
                var newChar = chars[random.Next(chars.Length)];
                password += newChar;
            }

            return password;
        }

        private static void PerformBankruptcy()
        {
            Game1.chatBox?.addMessage($"Bankruptcy requested. Seizing all assets of {Game1.player.Name}.", DebtManager.JOJA_COLOR);
            _trapExecutor.DebtManager.PerformBankruptcy();
            _trapExecutor.DebtManager.PrintPostBankruptcyMessages();
        }

        private static bool HandleSyncCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}sync")
            {
                return false;
            }

            _archipelago.Sync();
            return true;
        }

        private static bool HandlePrankCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}fish" &&
                message != $"{COMMAND_PREFIX}prank" &&
                message != $"{COMMAND_PREFIX}stop" &&
                message != $"{COMMAND_PREFIX}zelda" &&
                message != $"{COMMAND_PREFIX}april" &&
                message != $"{COMMAND_PREFIX}fool" &&
                message != $"{COMMAND_PREFIX}fools" &&
                message != $"{COMMAND_PREFIX}aprilfool" &&
                message != $"{COMMAND_PREFIX}aprilsfool")
            {
                return false;
            }

            FoolManager.TogglePrank(false);
            return true;
        }

        private static bool HandleHideEmptyLettersCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}letters")
            {
                return false;
            }

            var currentSetting = ModEntry.Instance.Config.HideEmptyArchipelagoLetters;
            var newSetting = !currentSetting;
            var status = newSetting ? "hidden" : "visible";
            ModEntry.Instance.Config.HideEmptyArchipelagoLetters = newSetting;
            Game1.chatBox?.addMessage($"Empty archipelago letters are now {status}. Changes will take effect when opening your mailbox", Color.Gold);
            return true;
        }

        private static bool HandleArcadeReleaseCommand(string message)
        {
            var arcadePrefix = $"{COMMAND_PREFIX}arcade_release ";
            if (!message.StartsWith(arcadePrefix))
            {
                return false;
            }

            var remainder = message.Substring(arcadePrefix.Length);

            var isJunimoCart = IsJunimoKart(remainder);
            var isPrairieKing = IsPrairieKing(remainder);

            if (!isJunimoCart && !isPrairieKing)
            {
                Game1.chatBox?.addMessage($"Unrecognized arcade game: {remainder} (Options: JotPK, JK)", Color.Gold);
                return true;
            }

            if (isJunimoCart)
            {
                if (!_archipelago.GetAllCheckedLocations().Keys.Contains(JunimoKartInjections.JK_VICTORY))
                {
                    Game1.chatBox?.addMessage($"You must complete Junimo Kart before releasing it", Color.Gold);
                    return true;
                }

                Game1.chatBox?.addMessage($"Releasing all remaining checks in Junimo Kart", Color.Gold);
                JunimoKartInjections.ReleaseJunimoKart();
                return true;
            }

            if (isPrairieKing)
            {
                if (!_archipelago.GetAllCheckedLocations().Keys.Contains(JotPKInjections.JOTPK_VICTORY))
                {
                    Game1.chatBox?.addMessage($"You must complete Journey of the Prairie King before releasing it", Color.Gold);
                    return true;
                }

                Game1.chatBox?.addMessage($"Releasing all remaining checks in Journey of the Prairie King", Color.Gold);
                JotPKInjections.ReleasePrairieKing();
                return true;
            }

            return false;
        }

        private static bool IsJunimoKart(string remainder)
        {
            var trimmedToMinimum = remainder.Replace(" ", "").Replace("-", "").Replace("_", "").ToLower();
            return trimmedToMinimum is "jk" or "junimokart" or "junimocart" or "junimo" or "kart" or "cart";
        }

        private static bool IsPrairieKing(string remainder)
        {
            var trimmedToMinimum = remainder.Replace(" ", "").Replace("-", "").Replace("_", "").ToLower();
            return trimmedToMinimum is "jotpk" or "journeyoftheprairieking" or "journey" or "prairieking" or "prairie" or "king";
        }

        private static bool HandleOverrideSpriteRandomizerCommand(string message)
        {
            if (!message.ToLower().StartsWith($"{COMMAND_PREFIX}sprite"))
            {
                return false;
            }

            var split = message.Split(' ');
            if (split.Length == 1)
            {
                Game1.chatBox?.addMessage($"Sprite Randomizer is currently at `{ModEntry.Instance.Config.SpriteRandomizer}` [Disabled|Enabled|Chaos]", Color.Gold);
                return true;
            }
            if (split.Length != 2)
            {
                Game1.chatBox?.addMessage($"Usage: `!!sprite [Disabled|Enabled|Chaos]`", Color.Gold);
                return true;
            }

            var choice = split[1].ToLower();
            switch (choice)
            {
                case "disabled":
                    ModEntry.Instance.Config.SpriteRandomizer = AppearanceRandomization.Disabled;
                    Game1.chatBox?.addMessage($"Sprite Randomizer is now disabled.", Color.Gold);
                    break;
                case "enabled":
                    ModEntry.Instance.Config.SpriteRandomizer = AppearanceRandomization.Enabled;
                    Game1.chatBox?.addMessage($"Sprite Randomizer is now enabled.", Color.Gold);
                    break;
                case "chaos":
                    ModEntry.Instance.Config.SpriteRandomizer = AppearanceRandomization.Chaos;
                    Game1.chatBox?.addMessage($"Sprite Randomizer is now enabled in chaos mode.", Color.Gold);
                    break;
                default:
                    Game1.chatBox?.addMessage($"Usage: `!!sprite [Disabled|Enabled|Chaos]`", Color.Gold);
                    break;

            }

            AppearanceRandomizer.GenerateSeededShuffledAppearances();
            AppearanceRandomizer.RefreshAllNPCs();
            return true;
        }

        private static bool HandleUnstuckCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}unstuck")
            {
                return false;
            }

            var success = _playerUnstucker.Unstuck();
            var response = success
                ? $"You have been moved back inbounds, be more careful next time"
                : $"Could not find suitable location to move. Consider !!sleep to end your day";
            Game1.chatBox?.addMessage(response, Color.Gold);

            return true;
        }

        private static bool HandleSleepCommand(string message)
        {
            if (!message.StartsWith($"{COMMAND_PREFIX}sleep"))
            {
                return false;
            }

            _playerSleeper.SleepCommand(message);
            return true;
        }

        private static void SetLastBedToFarmhouse()
        {
            try
            {
                var location = Game1.getLocationFromName("FarmHouse");
                if (location is not FarmHouse farmhouse)
                {
                    return;
                }

                Game1.player.lastSleepLocation.Set(farmhouse.NameOrUniqueName);
                var bedSpot = farmhouse.GetPlayerBedSpot();
                Game1.player.lastSleepPoint.Set(bedSpot);
                var bed = farmhouse.GetBed();
                if (bed == null)
                {
                    return;
                }

                Game1.player.mostRecentBed = bed.TileLocation;
                Game1.player.currentLocation.locationContextId = "Default";
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed at setting last bed. Error: {ex}");
            }
        }

        private static bool HandleHelpCommand(string message)
        {
            if (message != $"{COMMAND_PREFIX}help")
            {
                return false;
            }

            PrintCommandHelp();
            return true;
        }

        private static void PrintCommandHelp()
        {
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}help - Shows the list of client commands", Color.Gold);
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}goal - Shows your current Archipelago Goal", Color.Gold);
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}experience - Shows your current progressive skills experience levels", Color.Gold);
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}bank [deposit|withdraw] [amount] - Deposit or withdraw money from your shared bank account", Color.Gold);
            if (_archipelago.SlotData.Gifting)
            {
                Game1.chatBox?.addMessage($"{COMMAND_PREFIX}gift [slotName] - Sends your currently held item stack to a chosen player as a gift", Color.Gold);
            }
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}unstuck - Nudge your character if you are stuck in a wall", Color.Gold);
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}sleep - Immediately pass out, ending the day", Color.Gold);
            if (FoolManager.IsPrankDay())
            {
                Game1.chatBox?.addMessage($"{COMMAND_PREFIX}fish - Enable/Disable the April's Fool Prank", Color.Orange);
            }
#if DEBUG
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}sprite - Enable/Disable the sprite randomizer", Color.Gold);
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}sync - Sends a Sync packet to the Archipelago server", Color.Gold);
#endif
            Game1.chatBox?.addMessage($"{COMMAND_PREFIX}arcade_release [game] - Releases all remaining checks in an arcade machine that you have already completed", Color.Gold);

#if TILESANITY
            if (_archipelago.SlotData.Tilesanity != Tilesanity.Nope)
            {
                Game1.chatBox?.addMessage($"{COMMAND_PREFIX}where - Shows where you are and pointing at", Color.Gold);
                Game1.chatBox?.addMessage($"{COMMAND_PREFIX}tilesanity_ui - Toggles the tilesanity UI", Color.Gold);
                Game1.chatBox?.addMessage($"{COMMAND_PREFIX}tilesanity_ui_black - Toggles the tilesanity UI, but for Kaito", Color.Gold);
            }
#endif
        }
    }
}
