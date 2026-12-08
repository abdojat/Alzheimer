using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace Alzheimer.Client.UI
{
    public static class ClientLanguage
    {
        public static bool Arabic => PlayerPrefs.GetString("Alzheimer.Language", Application.systemLanguage == SystemLanguage.Arabic ? "ar" : "en") == "ar";
        public static void Toggle() { PlayerPrefs.SetString("Alzheimer.Language", Arabic ? "en" : "ar"); PlayerPrefs.Save(); }
        private static readonly Dictionary<string,string> Translations = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {

            { "Card", "\u0648\u0631\u0642\u0629" },
            { "Round results", "\u0646\u062a\u0627\u0626\u062c \u0627\u0644\u062c\u0648\u0644\u0629" },
            { "Reached 100 points:", "\u0648\u0635\u0644 \u0625\u0644\u0649 100 \u0646\u0642\u0637\u0629:" },
            { "MEMORY. MISCHIEF. FRIENDS.", "\u0630\u0627\u0643\u0631\u0629. \u0645\u0631\u062d. \u0623\u0635\u062f\u0642\u0627\u0621." },
            { "Your next game night starts here", "\u0644\u064a\u0644\u0629 \u0627\u0644\u0644\u0639\u0628 \u062a\u0628\u062f\u0623 \u0647\u0646\u0627" },
            { "Keep your cards close.", "\u0627\u062d\u062a\u0641\u0638 \u0628\u0623\u0648\u0631\u0627\u0642\u0643." },
            { "Your memory closer.", "\u0648\u062a\u0630\u0643\u0651\u0631\u0647\u0627 \u062c\u064a\u062f\u0627\u064b." },
            { "Four hidden cards. One unpredictable table. Draw, swap, and bluff your way to the lowest score \u2014 with friends on browser or Android.", "\u0623\u0631\u0628\u0639 \u0623\u0648\u0631\u0627\u0642 \u0645\u062e\u0641\u064a\u0629 \u0648\u0637\u0627\u0648\u0644\u0629 \u0645\u0644\u064a\u0626\u0629 \u0628\u0627\u0644\u0645\u0641\u0627\u062c\u0622\u062a. \u0627\u0633\u062d\u0628 \u0648\u0628\u062f\u0651\u0644 \u0648\u062d\u0627\u0648\u0644 \u0627\u0644\u062d\u0635\u0648\u0644 \u0639\u0644\u0649 \u0623\u0642\u0644 \u0645\u062c\u0645\u0648\u0639 \u0645\u0639 \u0623\u0635\u062f\u0642\u0627\u0626\u0643 \u0639\u0644\u0649 \u0627\u0644\u0645\u062a\u0635\u0641\u062d \u0623\u0648 \u0623\u0646\u062f\u0631\u0648\u064a\u062f." },
            { "Play now", "\u0627\u0644\u0639\u0628 \u0627\u0644\u0622\u0646" },
            { "How to play", "\u0637\u0631\u064a\u0642\u0629 \u0627\u0644\u0644\u0639\u0628" },
            { "2\u201310 players", "\u0662\u2013\u0661\u0660 \u0644\u0627\u0639\u0628\u064a\u0646" },
            { "A game of memory", "\u0644\u0639\u0628\u0629 \u0630\u0627\u0643\u0631\u0629" },
            { "No account needed", "\u062f\u0648\u0646 \u062d\u0633\u0627\u0628" },
            { "Alzheimer card table artwork", "\u0637\u0627\u0648\u0644\u0629 \u0623\u0648\u0631\u0627\u0642 \u0644\u0639\u0628\u0629 \u0623\u0644\u0632\u0647\u0627\u064a\u0645\u0631" },
            { "Good friends. Questionable memories.", "\u0623\u0635\u062f\u0642\u0627\u0621 \u0631\u0627\u0626\u0639\u0648\u0646. \u0630\u0627\u0643\u0631\u0629 \u0645\u0634\u0643\u0648\u0643 \u0628\u0647\u0627." },
            { "Take a seat", "\u062e\u0630 \u0645\u0643\u0627\u0646\u0643" },
            { "Create a table or join your friends with their room code.", "\u0623\u0646\u0634\u0626 \u0637\u0627\u0648\u0644\u0629 \u0623\u0648 \u0627\u0646\u0636\u0645 \u0628\u0631\u0645\u0632 \u063a\u0631\u0641\u0629 \u0623\u0635\u062f\u0642\u0627\u0626\u0643." },
            { "Your name", "\u0627\u0633\u0645\u0643" },
            { "Create room", "\u0625\u0646\u0634\u0627\u0621 \u063a\u0631\u0641\u0629" },
            { "Join room", "\u0627\u0644\u0627\u0646\u0636\u0645\u0627\u0645 \u0644\u063a\u0631\u0641\u0629" },
            { "Number of decks", "\u0639\u062f\u062f \u0645\u062c\u0645\u0648\u0639\u0627\u062a \u0627\u0644\u0648\u0631\u0642" },
            { "Seats at the table", "\u0639\u062f\u062f \u0627\u0644\u0645\u0642\u0627\u0639\u062f" },
            { "Room code", "\u0631\u0645\u0632 \u0627\u0644\u063a\u0631\u0641\u0629" },
            { "Share this code with friends on browser or Android.", "\u0634\u0627\u0631\u0643 \u0627\u0644\u0631\u0645\u0632 \u0645\u0639 \u0623\u0635\u062f\u0642\u0627\u0626\u0643 \u0639\u0644\u0649 \u0627\u0644\u0645\u062a\u0635\u0641\u062d \u0623\u0648 \u0623\u0646\u062f\u0631\u0648\u064a\u062f." },
            { "Ask the host for their six-digit room code.", "\u0627\u0637\u0644\u0628 \u0645\u0646 \u0627\u0644\u0645\u0636\u064a\u0641 \u0631\u0645\u0632 \u0627\u0644\u063a\u0631\u0641\u0629 \u0627\u0644\u0645\u0624\u0644\u0641 \u0645\u0646 \u0633\u062a\u0629 \u0623\u0631\u0642\u0627\u0645." },
            { "You", "\u0623\u0646\u062a" },
            { "Your cards", "\u0623\u0648\u0631\u0627\u0642\u0643" },
            { "Host", "\u0627\u0644\u0645\u0636\u064a\u0641" },
            { "Start game", "\u0628\u062f\u0621 \u0627\u0644\u0644\u0639\u0628" },
            { "Leave room", "\u0645\u063a\u0627\u062f\u0631\u0629 \u0627\u0644\u063a\u0631\u0641\u0629" },
            { "Waiting for the host to start.", "\u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0627\u0644\u0645\u0636\u064a\u0641 \u0644\u0628\u062f\u0621 \u0627\u0644\u0644\u0639\u0628." },
            { "Please wait\u2026", "\u064a\u0631\u062c\u0649 \u0627\u0644\u0627\u0646\u062a\u0638\u0627\u0631\u2026" },
            { "Guest rooms are temporary. Leaving or losing a connection during a match closes the room for everyone.", "\u0627\u0644\u063a\u0631\u0641 \u0645\u0624\u0642\u062a\u0629. \u0627\u0644\u0645\u063a\u0627\u062f\u0631\u0629 \u0623\u0648 \u0627\u0646\u0642\u0637\u0627\u0639 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0623\u062b\u0646\u0627\u0621 \u0627\u0644\u0645\u0628\u0627\u0631\u0627\u0629 \u064a\u063a\u0644\u0642 \u0627\u0644\u063a\u0631\u0641\u0629 \u0644\u0644\u062c\u0645\u064a\u0639." },
            { "Language", "\u0627\u0644\u0644\u063a\u0629" },
            { "Change theme", "\u062a\u063a\u064a\u064a\u0631 \u0627\u0644\u0645\u0638\u0647\u0631" },
            { "Settings", "\u0627\u0644\u0625\u0639\u062f\u0627\u062f\u0627\u062a" },
            { "Dismiss", "\u0625\u063a\u0644\u0627\u0642" },
            { "Sound effects", "\u0627\u0644\u0645\u0624\u062b\u0631\u0627\u062a \u0627\u0644\u0635\u0648\u062a\u064a\u0629" },
            { "Sound volume", "\u0645\u0633\u062a\u0648\u0649 \u0627\u0644\u0635\u0648\u062a" },
            { "Reduce animations", "\u062a\u0642\u0644\u064a\u0644 \u0627\u0644\u062d\u0631\u0643\u0629" },
            { "Vibration", "\u0627\u0644\u0627\u0647\u062a\u0632\u0627\u0632" },
            { "These preferences stay on this browser. Vibration requires browser and device support.", "\u062a\u064f\u062d\u0641\u0638 \u0627\u0644\u062a\u0641\u0636\u064a\u0644\u0627\u062a \u0641\u064a \u0647\u0630\u0627 \u0627\u0644\u0645\u062a\u0635\u0641\u062d. \u0627\u0644\u0627\u0647\u062a\u0632\u0627\u0632 \u064a\u062a\u0637\u0644\u0628 \u062f\u0639\u0645 \u0627\u0644\u062c\u0647\u0627\u0632 \u0648\u0627\u0644\u0645\u062a\u0635\u0641\u062d." },
            { "Card values: Joker \u22121 \u00b7 Ace 1 \u00b7 2\u20139 face value \u00b7 10 zero \u00b7 J/Q/K 20. Lowest cumulative score wins when someone reaches 100.", "\u0627\u0644\u0642\u064a\u0645: \u0627\u0644\u062c\u0648\u0643\u0631 \u2212\u0661 \u00b7 \u0627\u0644\u0622\u0633 \u0661 \u00b7 \u0662\u2013\u0669 \u0628\u0642\u064a\u0645\u062a\u0647\u0627 \u00b7 \u0661\u0660 \u0635\u0641\u0631 \u00b7 \u0627\u0644\u0634\u0628 \u0648\u0627\u0644\u0628\u0646\u062a \u0648\u0627\u0644\u0634\u0627\u064a\u0628 \u0662\u0660. \u064a\u0641\u0648\u0632 \u0623\u0642\u0644 \u0645\u062c\u0645\u0648\u0639 \u0639\u0646\u062f\u0645\u0627 \u064a\u0635\u0644 \u0623\u062d\u062f\u0647\u0645 \u0625\u0644\u0649 \u0661\u0660\u0660." },
            { "Return to lobby", "\u0627\u0644\u0639\u0648\u062f\u0629 \u0644\u0644\u063a\u0631\u0641\u0629" },
            { "Draw card", "\u0627\u0633\u062d\u0628 \u0648\u0631\u0642\u0629" },
            { "Draw pile", "\u0643\u0648\u0645\u0629 \u0627\u0644\u0633\u062d\u0628" },
            { "Discard pile", "\u0643\u0648\u0645\u0629 \u0627\u0644\u0631\u0645\u064a" },
            { "Discard drawn card", "\u0627\u0631\u0645\u0650 \u0627\u0644\u0648\u0631\u0642\u0629 \u0627\u0644\u0645\u0633\u062d\u0648\u0628\u0629" },
            { "Replace selected card", "\u0627\u0633\u062a\u0628\u062f\u0644 \u0627\u0644\u0648\u0631\u0642\u0629 \u0627\u0644\u0645\u062d\u062f\u062f\u0629" },
            { "Activate ability", "\u062a\u0641\u0639\u064a\u0644 \u0627\u0644\u0642\u062f\u0631\u0629" },
            { "Jack \u00b7 peek at your card", "\u0627\u0644\u0634\u0628 \u00b7 \u0627\u0643\u0634\u0641 \u0648\u0631\u0642\u0629 \u0644\u0643" },
            { "Queen \u00b7 discard your card", "\u0627\u0644\u0628\u0646\u062a \u00b7 \u0627\u0631\u0645\u0650 \u0648\u0631\u0642\u0629 \u0644\u0643" },
            { "King \u00b7 blind swap", "\u0627\u0644\u0634\u0627\u064a\u0628 \u00b7 \u062a\u0628\u062f\u064a\u0644 \u0645\u062e\u0641\u064a" },
            { "Confirm", "\u062a\u0623\u0643\u064a\u062f" },
            { "Cancel", "\u0625\u0644\u063a\u0627\u0621" },
            { "Confirm blind swap", "\u062a\u0623\u0643\u064a\u062f \u0627\u0644\u062a\u0628\u062f\u064a\u0644 \u0627\u0644\u0645\u062e\u0641\u064a" },
            { "Both selected cards stay face down. Neither player sees the received card.", "\u062a\u0628\u0642\u0649 \u0627\u0644\u0648\u0631\u0642\u062a\u0627\u0646 \u0645\u062e\u0641\u064a\u062a\u064a\u0646. \u0644\u0627 \u064a\u0631\u0649 \u0623\u064a \u0644\u0627\u0639\u0628 \u0627\u0644\u0648\u0631\u0642\u0629 \u0627\u0644\u062a\u064a \u064a\u0633\u062a\u0644\u0645\u0647\u0627." },
            { "Peek at two selected cards", "\u0627\u0643\u0634\u0641 \u0627\u0644\u0648\u0631\u0642\u062a\u064a\u0646 \u0627\u0644\u0645\u062d\u062f\u062f\u062a\u064a\u0646" },
            { "Select two of your own cards to remember.", "\u0627\u062e\u062a\u0631 \u0648\u0631\u0642\u062a\u064a\u0646 \u0645\u0646 \u064a\u062f\u0643 \u0644\u062a\u062a\u0630\u0643\u0631\u0647\u0645\u0627." },
            { "Waiting for everyone to finish their initial peeks.", "\u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0625\u0643\u0645\u0627\u0644 \u0627\u0644\u062c\u0645\u064a\u0639 \u0644\u0644\u0643\u0634\u0641 \u0627\u0644\u0623\u0648\u0644\u064a." },
            { "Your turn. Draw a card from the center.", "\u062f\u0648\u0631\u0643. \u0627\u0633\u062d\u0628 \u0648\u0631\u0642\u0629 \u0645\u0646 \u0627\u0644\u0648\u0633\u0637." },
            { "Keep your drawn card by selecting a hand position, discard it, or use its ability.", "\u0627\u062e\u062a\u0631 \u0645\u0648\u0636\u0639\u0627\u064b \u0644\u0627\u0633\u062a\u0628\u062f\u0627\u0644 \u0627\u0644\u0648\u0631\u0642\u0629\u060c \u0623\u0648 \u0627\u0631\u0645\u0647\u0627\u060c \u0623\u0648 \u0627\u0633\u062a\u062e\u062f\u0645 \u0642\u062f\u0631\u062a\u0647\u0627." },
            { "Select one of your own cards.", "\u0627\u062e\u062a\u0631 \u0648\u0631\u0642\u0629 \u0645\u0646 \u064a\u062f\u0643." },
            { "Select your card, then an opponent\u2019s card for a blind swap.", "\u0627\u062e\u062a\u0631 \u0648\u0631\u0642\u062a\u0643 \u062b\u0645 \u0648\u0631\u0642\u0629 \u062e\u0635\u0645 \u0644\u0644\u062a\u0628\u062f\u064a\u0644 \u0627\u0644\u0645\u062e\u0641\u064a." },
            { "Call Alzheimer or end your turn to open reactions.", "\u0646\u0627\u062f\u0650 \u0623\u0644\u0632\u0647\u0627\u064a\u0645\u0631 \u0623\u0648 \u0623\u0646\u0647\u0650 \u062f\u0648\u0631\u0643 \u0644\u0641\u062a\u062d \u0627\u0644\u0631\u0645\u064a." },
            { "Call Alzheimer", "\u0646\u0627\u062f\u0650 \u0623\u0644\u0632\u0647\u0627\u064a\u0645\u0631" },
            { "End turn", "\u0625\u0646\u0647\u0627\u0621 \u0627\u0644\u062f\u0648\u0631" },
            { "Throw selected card", "\u0627\u0631\u0645\u0650 \u0627\u0644\u0648\u0631\u0642\u0629 \u0627\u0644\u0645\u062d\u062f\u062f\u0629" },
            { "Done", "\u0627\u0646\u062a\u0647\u064a\u062a" },
            { "Done \u2014 you cannot throw again this window.", "\u0627\u0646\u062a\u0647\u064a\u062a \u2014 \u0644\u0627 \u064a\u0645\u0643\u0646\u0643 \u0627\u0644\u0631\u0645\u064a \u0645\u062c\u062f\u062f\u0627\u064b \u0641\u064a \u0647\u0630\u0647 \u0627\u0644\u0646\u0627\u0641\u0630\u0629." },
            { "Reaction window", "\u0646\u0627\u0641\u0630\u0629 \u0627\u0644\u0631\u0645\u064a" },
            { "Throw any number of your cards. Matching uses rank only. The server resolves every attempt.", "\u0627\u0631\u0645\u0650 \u0623\u064a \u0639\u062f\u062f \u0645\u0646 \u0623\u0648\u0631\u0627\u0642\u0643. \u0627\u0644\u062a\u0637\u0627\u0628\u0642 \u0628\u0627\u0644\u0631\u062a\u0628\u0629 \u0641\u0642\u0637 \u0648\u0627\u0644\u062e\u0627\u062f\u0645 \u064a\u062d\u0633\u0645 \u0643\u0644 \u0645\u062d\u0627\u0648\u0644\u0629." },
            { "Time remaining", "\u0627\u0644\u0648\u0642\u062a \u0627\u0644\u0645\u062a\u0628\u0642\u064a" },
            { "Waiting for server\u2026", "\u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0627\u0644\u062e\u0627\u062f\u0645\u2026" },
            { "Your drawn card", "\u0648\u0631\u0642\u062a\u0643 \u0627\u0644\u0645\u0633\u062d\u0648\u0628\u0629" },
            { "Hide cards", "\u0625\u062e\u0641\u0627\u0621 \u0627\u0644\u0623\u0648\u0631\u0627\u0642" },
            { "View drawn card", "\u0639\u0631\u0636 \u0627\u0644\u0648\u0631\u0642\u0629 \u0627\u0644\u0645\u0633\u062d\u0648\u0628\u0629" },
            { "TURN", "\u0627\u0644\u062f\u0648\u0631" },
            { "Score", "\u0627\u0644\u0645\u062c\u0645\u0648\u0639" },
            { "Penalty", "\u0639\u0642\u0648\u0628\u0629" },
            { "Base", "\u0627\u0644\u0623\u0633\u0627\u0633\u064a" },
            { "Round score", "\u0646\u0642\u0627\u0637 \u0627\u0644\u062c\u0648\u0644\u0629" },
            { "Total", "\u0627\u0644\u0625\u062c\u0645\u0627\u0644\u064a" },
            { "The server has dealt the next round. Close this panel to continue.", "\u0648\u0632\u0651\u0639 \u0627\u0644\u062e\u0627\u062f\u0645 \u0627\u0644\u062c\u0648\u0644\u0629 \u0627\u0644\u062a\u0627\u0644\u064a\u0629. \u0623\u063a\u0644\u0642 \u0647\u0630\u0647 \u0627\u0644\u0646\u0627\u0641\u0630\u0629 \u0644\u0644\u0645\u062a\u0627\u0628\u0639\u0629." },
            { "Match complete", "\u0627\u0646\u062a\u0647\u062a \u0627\u0644\u0645\u0628\u0627\u0631\u0627\u0629" },
            { "Continue", "\u0645\u062a\u0627\u0628\u0639\u0629" },
            { "View last results", "\u0639\u0631\u0636 \u0622\u062e\u0631 \u0646\u062a\u0627\u0626\u062c" },
            { "Incorrect throw. Your card returned; the server applied a penalty card or +10 points.", "\u0631\u0645\u064a\u0629 \u062e\u0627\u0637\u0626\u0629. \u0639\u0627\u062f\u062a \u0648\u0631\u0642\u062a\u0643 \u0648\u0637\u0628\u0651\u0642 \u0627\u0644\u062e\u0627\u062f\u0645 \u0648\u0631\u0642\u0629 \u0639\u0642\u0648\u0628\u0629 \u0623\u0648 \u0661\u0660 \u0646\u0642\u0627\u0637." },
            { "Ability expired without effect.", "\u0627\u0646\u062a\u0647\u0649 \u0648\u0642\u062a \u0627\u0644\u0642\u062f\u0631\u0629 \u062f\u0648\u0646 \u062a\u0623\u062b\u064a\u0631." },
            { "Draw pile exhausted", "\u0646\u0641\u062f\u062a \u0643\u0648\u0645\u0629 \u0627\u0644\u0633\u062d\u0628" },
            { "Final turns completed", "\u0627\u0643\u062a\u0645\u0644\u062a \u0627\u0644\u0623\u062f\u0648\u0627\u0631 \u0627\u0644\u0623\u062e\u064a\u0631\u0629" },
            { "Peek complete", "\u0627\u0643\u062a\u0645\u0644 \u0627\u0644\u0643\u0634\u0641" },
            { "Join a room to play.", "\u0627\u0646\u0636\u0645 \u0644\u063a\u0631\u0641\u0629 \u0644\u062a\u0644\u0639\u0628." },
            { "Leave this match? The room will close for everyone.", "\u0647\u0644 \u062a\u0631\u064a\u062f \u0627\u0644\u0645\u063a\u0627\u062f\u0631\u0629\u061f \u0633\u062a\u064f\u063a\u0644\u0642 \u0627\u0644\u063a\u0631\u0641\u0629 \u0644\u0644\u062c\u0645\u064a\u0639." },
            { "For more room at a crowded table, try landscape.", "\u062c\u0631\u0651\u0628 \u0627\u0644\u0648\u0636\u0639 \u0627\u0644\u0623\u0641\u0642\u064a \u0644\u0645\u0633\u0627\u062d\u0629 \u0623\u0643\u0628\u0631 \u0639\u0646\u062f \u0627\u0632\u062f\u062d\u0627\u0645 \u0627\u0644\u0637\u0627\u0648\u0644\u0629." },
            { "Remember two", "\u062a\u0630\u0643\u0651\u0631 \u0648\u0631\u0642\u062a\u064a\u0646" },
            { "Peek at two of your four hidden cards. Then turn them back down.", "\u0627\u0646\u0638\u0631 \u0625\u0644\u0649 \u0648\u0631\u0642\u062a\u064a\u0646 \u0645\u0646 \u0623\u0648\u0631\u0627\u0642\u0643 \u0627\u0644\u0623\u0631\u0628\u0639 \u062b\u0645 \u0623\u0639\u062f \u0625\u062e\u0641\u0627\u0621\u0647\u0645\u0627." },
            { "Make your move", "\u0627\u0644\u0639\u0628 \u062f\u0648\u0631\u0643" },
            { "Draw every turn. Replace a card, discard, or activate a drawn Jack, Queen or King.", "\u0627\u0633\u062d\u0628 \u0643\u0644 \u062f\u0648\u0631. \u0627\u0633\u062a\u0628\u062f\u0644 \u0623\u0648 \u0627\u0631\u0645\u0650 \u0623\u0648 \u0641\u0639\u0651\u0644 \u0642\u062f\u0631\u0629 \u0627\u0644\u0634\u0628 \u0623\u0648 \u0627\u0644\u0628\u0646\u062a \u0623\u0648 \u0627\u0644\u0634\u0627\u064a\u0628 \u0627\u0644\u0645\u0633\u062d\u0648\u0628." },
            { "Trust your memory", "\u062b\u0642 \u0628\u0630\u0627\u0643\u0631\u062a\u0643" },
            { "After an ended turn, throw matching ranks. A wrong guess brings a penalty.", "\u0628\u0639\u062f \u0625\u0646\u0647\u0627\u0621 \u0627\u0644\u062f\u0648\u0631\u060c \u0627\u0631\u0645\u0650 \u0627\u0644\u0631\u062a\u0628 \u0627\u0644\u0645\u0637\u0627\u0628\u0642\u0629. \u0627\u0644\u062a\u062e\u0645\u064a\u0646 \u0627\u0644\u062e\u0627\u0637\u0626 \u064a\u0633\u0628\u0628 \u0639\u0642\u0648\u0628\u0629." },
            { "After resolving your draw, call when you think your score is lowest. Everyone else gets a final turn.", "\u0628\u0639\u062f \u062d\u0633\u0645 \u0648\u0631\u0642\u062a\u0643\u060c \u0646\u0627\u062f\u0650 \u0639\u0646\u062f\u0645\u0627 \u062a\u0638\u0646 \u0623\u0646 \u0645\u062c\u0645\u0648\u0639\u0643 \u0627\u0644\u0623\u0642\u0644. \u064a\u0644\u0639\u0628 \u0627\u0644\u0622\u062e\u0631\u0648\u0646 \u062f\u0648\u0631\u0627\u064b \u0623\u062e\u064a\u0631\u0627\u064b." },
            { "Ready to play", "\u062c\u0627\u0647\u0632 \u0644\u0644\u0639\u0628" },
            { "Connecting \u00b7 the server may be waking up\u2026", "\u062c\u0627\u0631\u064d \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u00b7 \u0642\u062f \u064a\u0633\u062a\u064a\u0642\u0638 \u0627\u0644\u062e\u0627\u062f\u0645\u2026" },
            { "Connected", "\u0645\u062a\u0635\u0644" },
            { "Connected to server.", "\u062a\u0645 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0628\u0627\u0644\u062e\u0627\u062f\u0645." },
            { "Connection restored.", "\u0627\u0633\u062a\u064f\u0639\u064a\u062f \u0627\u0644\u0627\u062a\u0635\u0627\u0644." },
            { "Connection failed", "\u0641\u0634\u0644 \u0627\u0644\u0627\u062a\u0635\u0627\u0644" },
            { "Connection lost", "\u0627\u0646\u0642\u0637\u0639 \u0627\u0644\u0627\u062a\u0635\u0627\u0644" },
            { "Set NEXT_PUBLIC_ALZHEIMER_SERVER_URL to the server origin to connect.", "\u0627\u0636\u0628\u0637 NEXT_PUBLIC_ALZHEIMER_SERVER_URL \u0639\u0644\u0649 \u0639\u0646\u0648\u0627\u0646 \u0627\u0644\u062e\u0627\u062f\u0645 \u0644\u0644\u0627\u062a\u0635\u0627\u0644." },
            { "The server URL must be an HTTP(S) origin with no path or credentials. HTTPS pages require an HTTPS server.", "\u064a\u062c\u0628 \u0623\u0646 \u064a\u0643\u0648\u0646 \u0639\u0646\u0648\u0627\u0646 \u0627\u0644\u062e\u0627\u062f\u0645 HTTP(S) \u062f\u0648\u0646 \u0645\u0633\u0627\u0631 \u0623\u0648 \u0628\u064a\u0627\u0646\u0627\u062a \u062f\u062e\u0648\u0644. \u0635\u0641\u062d\u0627\u062a HTTPS \u062a\u062a\u0637\u0644\u0628 \u062e\u0627\u062f\u0645\u0627\u064b \u0622\u0645\u0646\u0627\u064b." },
            { "Could not reach the server. Check your connection and frontend origin configuration, then try again. A sleeping server may take a minute to wake up.", "\u062a\u0639\u0630\u0651\u0631 \u0627\u0644\u0648\u0635\u0648\u0644 \u0644\u0644\u062e\u0627\u062f\u0645. \u062a\u062d\u0642\u0642 \u0645\u0646 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0648\u0625\u0639\u062f\u0627\u062f \u0639\u0646\u0648\u0627\u0646 \u0627\u0644\u0645\u062a\u0635\u0641\u062d \u062b\u0645 \u062d\u0627\u0648\u0644 \u0645\u062c\u062f\u062f\u0627\u064b. \u0642\u062f \u064a\u0633\u062a\u063a\u0631\u0642 \u0627\u0633\u062a\u064a\u0642\u0627\u0638 \u0627\u0644\u062e\u0627\u062f\u0645 \u062f\u0642\u064a\u0642\u0629." },
            { "The request failed. Check the room code, capacity and connection. Active games cannot be joined.", "\u0641\u0634\u0644 \u0627\u0644\u0637\u0644\u0628. \u062a\u062d\u0642\u0642 \u0645\u0646 \u0631\u0645\u0632 \u0627\u0644\u063a\u0631\u0641\u0629 \u0648\u0633\u0639\u062a\u0647\u0627 \u0648\u0627\u0644\u0627\u062a\u0635\u0627\u0644. \u0644\u0627 \u064a\u0645\u0643\u0646 \u0627\u0644\u0627\u0646\u0636\u0645\u0627\u0645 \u0644\u0645\u0628\u0627\u0631\u0627\u0629 \u0628\u062f\u0623\u062a." },
            { "Connection lost. The room cannot be resumed. An active match closes for everyone; return to the lobby to create a new room.", "\u0627\u0646\u0642\u0637\u0639 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0648\u0644\u0627 \u064a\u0645\u0643\u0646 \u0627\u0633\u062a\u0626\u0646\u0627\u0641 \u0627\u0644\u063a\u0631\u0641\u0629. \u062a\u064f\u063a\u0644\u0642 \u0627\u0644\u0645\u0628\u0627\u0631\u0627\u0629 \u0644\u0644\u062c\u0645\u064a\u0639\u061b \u0639\u062f \u0644\u0625\u0646\u0634\u0627\u0621 \u063a\u0631\u0641\u0629 \u062c\u062f\u064a\u062f\u0629." },
            { "The room closed because a player left or disconnected. Create or join a new room.", "\u0623\u064f\u063a\u0644\u0642\u062a \u0627\u0644\u063a\u0631\u0641\u0629 \u0628\u0633\u0628\u0628 \u0645\u063a\u0627\u062f\u0631\u0629 \u0644\u0627\u0639\u0628 \u0623\u0648 \u0627\u0646\u0642\u0637\u0627\u0639\u0647. \u0623\u0646\u0634\u0626 \u063a\u0631\u0641\u0629 \u062c\u062f\u064a\u062f\u0629 \u0623\u0648 \u0627\u0646\u0636\u0645 \u0644\u0623\u062e\u0631\u0649." },
            { "Server configuration could not be loaded.", "\u062a\u0639\u0630\u0651\u0631 \u062a\u062d\u0645\u064a\u0644 \u0625\u0639\u062f\u0627\u062f\u0627\u062a \u0627\u0644\u062e\u0627\u062f\u0645." },
            { "The server rejected this action. Check the latest table state and try again.", "\u0631\u0641\u0636 \u0627\u0644\u062e\u0627\u062f\u0645 \u0627\u0644\u0625\u062c\u0631\u0627\u0621. \u062a\u062d\u0642\u0642 \u0645\u0646 \u062d\u0627\u0644\u0629 \u0627\u0644\u0637\u0627\u0648\u0644\u0629 \u0627\u0644\u062d\u0627\u0644\u064a\u0629 \u0648\u062d\u0627\u0648\u0644 \u0645\u062c\u062f\u062f\u0627\u064b." },
            { "Only the host can start the game.", "\u0627\u0644\u0645\u0636\u064a\u0641 \u0648\u062d\u062f\u0647 \u064a\u0633\u062a\u0637\u064a\u0639 \u0628\u062f\u0621 \u0627\u0644\u0644\u0639\u0628." },
            { "At least two players must join before starting.", "\u064a\u0644\u0632\u0645 \u0627\u0646\u0636\u0645\u0627\u0645 \u0644\u0627\u0639\u0628\u064a\u0646 \u0639\u0644\u0649 \u0627\u0644\u0623\u0642\u0644." },
            { "You already marked Done in this window.", "\u0633\u0628\u0642 \u0623\u0646 \u0623\u0646\u0647\u064a\u062a \u0627\u0644\u0631\u0645\u064a \u0641\u064a \u0647\u0630\u0647 \u0627\u0644\u0646\u0627\u0641\u0630\u0629." },
            { "That reaction window has ended.", "\u0627\u0646\u062a\u0647\u062a \u0646\u0627\u0641\u0630\u0629 \u0627\u0644\u0631\u0645\u064a \u062a\u0644\u0643." },
            { "The ability deadline passed.", "\u0627\u0646\u062a\u0647\u0649 \u0648\u0642\u062a \u0627\u0644\u0642\u062f\u0631\u0629." },
            { "The match has already started.", "\u0628\u062f\u0623\u062a \u0627\u0644\u0645\u0628\u0627\u0631\u0627\u0629 \u0628\u0627\u0644\u0641\u0639\u0644." },
            { "This client and server use incompatible protocol versions.", "\u0625\u0635\u062f\u0627\u0631 \u0627\u0644\u0628\u0631\u0648\u062a\u0648\u0643\u0648\u0644 \u063a\u064a\u0631 \u0645\u062a\u0648\u0627\u0641\u0642 \u0628\u064a\u0646 \u0627\u0644\u0639\u0645\u064a\u0644 \u0648\u0627\u0644\u062e\u0627\u062f\u0645." },
            { "Your card was switched", "\u062a\u0645 \u062a\u0628\u062f\u064a\u0644 \u0648\u0631\u0642\u062a\u0643" },
            { "A King swapped these two positions. Both cards stay face down; your incoming card is unknown.", "\u0628\u062f\u0651\u0644 \u0627\u0644\u0634\u0627\u064a\u0628 \u0647\u0630\u064a\u0646 \u0627\u0644\u0645\u0648\u0636\u0639\u064a\u0646. \u062a\u0628\u0642\u0649 \u0627\u0644\u0648\u0631\u0642\u062a\u0627\u0646 \u0645\u062e\u0641\u064a\u062a\u064a\u0646\u060c \u0648\u0648\u0631\u0642\u062a\u0643 \u0627\u0644\u062c\u062f\u064a\u062f\u0629 \u0645\u062c\u0647\u0648\u0644\u0629." },
            { "The lowest total score wins. Start again in this room or leave the room.", "\u064a\u0641\u0648\u0632 \u0635\u0627\u062d\u0628 \u0623\u0642\u0644 \u0645\u062c\u0645\u0648\u0639 \u0646\u0642\u0627\u0637. \u0627\u0644\u0639\u0628 \u0645\u062c\u062f\u062f\u0627\u064b \u0641\u064a \u0647\u0630\u0647 \u0627\u0644\u063a\u0631\u0641\u0629 \u0623\u0648 \u063a\u0627\u062f\u0631\u0647\u0627." },
            { "You won!", "\u0644\u0642\u062f \u0641\u0632\u062a!" },
            { "Start again", "\u0627\u0644\u0639\u0628 \u0645\u062c\u062f\u062f\u0627\u064b" },
            { "The host can start a fresh match for everyone in this room.", "\u064a\u0645\u0643\u0646 \u0644\u0644\u0645\u0636\u064a\u0641 \u0628\u062f\u0621 \u0645\u0628\u0627\u0631\u0627\u0629 \u062c\u062f\u064a\u062f\u0629 \u0644\u0644\u062c\u0645\u064a\u0639 \u0641\u064a \u0647\u0630\u0647 \u0627\u0644\u063a\u0631\u0641\u0629." },
            { "ALZHEIMER", "\u0623\u0644\u0632\u0647\u0627\u064a\u0645\u0631" },
            { "Keep your cards close. Remember what matters.", "\u0627\u062d\u0641\u0638 \u0623\u0648\u0631\u0627\u0642\u0643 \u0648\u062a\u0630\u0643\u0631 \u0645\u0627 \u064a\u0647\u0645." },
            { "DECKS \u00b7 1\u20134", "\u0627\u0644\u0631\u0632\u0645 1-4" },
            { "SEATS \u00b7 2\u201310", "\u0627\u0644\u0645\u0642\u0627\u0639\u062f 2-10" },
            { "ROOM CODE \u00b7 TO JOIN", "\u0631\u0645\u0632 \u0627\u0644\u063a\u0631\u0641\u0629" },
            { "YOUR TABLE", "\u0637\u0627\u0648\u0644\u062a\u0643" },
            { "Create a table or join a friend.", "\u0623\u0646\u0634\u0626 \u063a\u0631\u0641\u0629 \u0623\u0648 \u0627\u0646\u0636\u0645 \u0625\u0644\u0649 \u0635\u062f\u064a\u0642." },
            { "Display name", "\u0627\u0633\u0645 \u0627\u0644\u0644\u0627\u0639\u0628" },
            { "6-digit room code", "\u0631\u0645\u0632 \u0645\u0646 \u0633\u062a\u0629 \u0623\u0631\u0642\u0627\u0645" },
            { "START MATCH", "\u0627\u0628\u062f\u0623 \u0627\u0644\u0645\u0628\u0627\u0631\u0627\u0629" },
            { "CONNECT", "\u0627\u062a\u0635\u0627\u0644" },
            { "YOUR SETTINGS", "\u0625\u0639\u062f\u0627\u062f\u0627\u062a\u0643" },
            { "Sound", "\u0627\u0644\u0635\u0648\u062a" },
            { "Reduced motion", "\u062a\u0642\u0644\u064a\u0644 \u0627\u0644\u062d\u0631\u0643\u0629" },
            { "CLOSE", "\u0625\u063a\u0644\u0627\u0642" },
            { "DRAW", "\u0633\u062d\u0628" },
            { "DISCARD", "\u0627\u0644\u0645\u0647\u0645\u0644\u0627\u062a" },
            { "YOUR DRAW", "\u0648\u0631\u0642\u062a\u0643" },
            { "LEAVE TABLE", "\u063a\u0627\u062f\u0631 \u0627\u0644\u0637\u0627\u0648\u0644\u0629" },
            { "PEEK TWO CARDS", "\u0634\u0627\u0647\u062f \u0648\u0631\u0642\u062a\u064a\u0646" },
            { "REACTION DONE", "\u0627\u0646\u062a\u0647\u064a\u062a" },
            { "DONE - THROWING LOCKED", "\u0627\u0646\u062a\u0647\u064a\u062a \u2014 \u0627\u0644\u0631\u0645\u064a \u0645\u063a\u0644\u0642" },
            { "REACTION WINDOW CLOSED", "\u0627\u0646\u062a\u0647\u062a \u0645\u0647\u0644\u0629 \u0627\u0644\u0631\u062f" },
            { "DISCARD DRAWN", "\u062a\u062e\u0644\u0635 \u0645\u0646 \u0627\u0644\u0645\u0633\u062d\u0648\u0628\u0629" },
            { "KEEP IN SELECTED SLOT", "\u0627\u0633\u062a\u0628\u062f\u0644 \u0627\u0644\u0645\u062d\u062f\u062f\u0629" },
            { "REVEAL SELECTED (5 SEC)", "\u0627\u0639\u0631\u0636 \u0627\u0644\u0645\u062d\u062f\u062f (\u0665 \u062b\u0648\u0627\u0646)" },
            { "REVEAL DRAWN CARD (5 SEC)", "\u0627\u0639\u0631\u0636 \u0627\u0644\u0645\u0633\u062d\u0648\u0628\u0629 (\u0665 \u062b\u0648\u0627\u0646)" },
            { "HIDE ROUND RESULTS", "\u0625\u062e\u0641\u0627\u0621 \u0627\u0644\u0646\u062a\u0627\u0626\u062c" },
            { "ABILITY WINDOW CLOSED", "\u0627\u0646\u062a\u0647\u062a \u0645\u0647\u0644\u0629 \u0627\u0644\u0642\u062f\u0631\u0629" },
            { "RESOLVE JACK ON SELECTED", "\u0634\u0627\u0647\u062f \u0627\u0644\u0645\u062d\u062f\u062f" },
            { "RESOLVE QUEEN ON SELECTED", "\u062a\u062e\u0644\u0635 \u0645\u0646 \u0627\u0644\u0645\u062d\u062f\u062f" },
            { "SELECT YOUR CARD TO SWAP", "\u062d\u062f\u062f \u0648\u0631\u0642\u062a\u0643 \u0644\u0644\u062a\u0628\u062f\u064a\u0644" },
            { "TAP AN OPPONENT CARD", "\u0627\u0636\u063a\u0637 \u0648\u0631\u0642\u0629 \u0627\u0644\u062e\u0635\u0645" },
            { "CONFIRM SWAP", "\u062a\u0623\u0643\u064a\u062f \u0627\u0644\u062a\u0628\u062f\u064a\u0644" },
            { "CANCEL SELECTION", "\u0625\u0644\u063a\u0627\u0621 \u0627\u0644\u062a\u062d\u062f\u064a\u062f" },
            { "Connecting automatically...", "\u062c\u0627\u0631 \u0627\u0644\u0627\u062a\u0635\u0627\u0644..." },
            { "Already connected.", "\u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0642\u0627\u0626\u0645 \u0628\u0627\u0644\u0641\u0639\u0644." },
            { "Connection is already in progress.", "\u062c\u0627\u0631\u064d \u0625\u0646\u0634\u0627\u0621 \u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0628\u0627\u0644\u0641\u0639\u0644." },
            { "Server URL is unavailable.", "\u0639\u0646\u0648\u0627\u0646 \u0627\u0644\u062e\u0627\u062f\u0645 \u063a\u064a\u0631 \u0645\u062a\u0627\u062d." },
            { "Connection cancelled.", "\u0623\u0644\u063a\u064a \u0627\u0644\u0627\u062a\u0635\u0627\u0644." },
            { "Disconnected.", "\u0627\u0646\u0642\u0637\u0639 \u0627\u0644\u0627\u062a\u0635\u0627\u0644." },
            { "Left room. Create or join another table.", "\u063a\u0627\u062f\u0631\u062a \u0627\u0644\u063a\u0631\u0641\u0629. \u0623\u0646\u0634\u0626 \u0637\u0627\u0648\u0644\u0629 \u0623\u062e\u0631\u0649 \u0623\u0648 \u0627\u0646\u0636\u0645 \u0625\u0644\u064a\u0647\u0627." },
            { "ReconnectionFailed", "\u0641\u0634\u0644\u062a \u0625\u0639\u0627\u062f\u0629 \u0627\u0644\u0627\u062a\u0635\u0627\u0644." },
            { "RoomClosed", "\u0623\u063a\u0644\u0642\u062a \u0627\u0644\u063a\u0631\u0641\u0629." },
            { "AlreadyConnected", "\u0627\u0644\u0627\u062a\u0635\u0627\u0644 \u0642\u0627\u0626\u0645 \u0628\u0627\u0644\u0641\u0639\u0644." },
            { "ConnectionLost", "\u0627\u0646\u0642\u0637\u0639 \u0627\u0644\u0627\u062a\u0635\u0627\u0644." },
            { "Waiting for server state", "\u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0627\u0644\u062e\u0627\u062f\u0645" },
            { "Waiting for authorized state", "\u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0627\u0644\u062d\u0627\u0644\u0629 \u0627\u0644\u0645\u0639\u062a\u0645\u062f\u0629" },
            { "Tap the draw pile to draw a card.", "\u0627\u0636\u063a\u0637 \u0627\u0644\u0631\u0632\u0645\u0629 \u0644\u0633\u062d\u0628 \u0648\u0631\u0642\u0629." },
            { "Waiting for the other players to peek.", "\u0628\u0627\u0646\u062a\u0638\u0627\u0631 \u0628\u0642\u064a\u0629 \u0627\u0644\u0644\u0627\u0639\u0628\u064a\u0646." },
            { "Choose a card", "\u0627\u062e\u062a\u0631 \u0648\u0631\u0642\u0629" },
            { "Submitting action...", "\u062c\u0627\u0631 \u0625\u0631\u0633\u0627\u0644 \u0627\u0644\u062d\u0631\u0643\u0629..." },
        };
        private static readonly Dictionary<char,char[]> Forms = new Dictionary<char,char[]>
        {
            { (char)1649, new char[] { (char)64336,(char)64337,(char)0,(char)0 } },
            { (char)1659, new char[] { (char)64338,(char)64339,(char)64340,(char)64341 } },
            { (char)1662, new char[] { (char)64342,(char)64343,(char)64344,(char)64345 } },
            { (char)1664, new char[] { (char)64346,(char)64347,(char)64348,(char)64349 } },
            { (char)1658, new char[] { (char)64350,(char)64351,(char)64352,(char)64353 } },
            { (char)1663, new char[] { (char)64354,(char)64355,(char)64356,(char)64357 } },
            { (char)1657, new char[] { (char)64358,(char)64359,(char)64360,(char)64361 } },
            { (char)1700, new char[] { (char)64362,(char)64363,(char)64364,(char)64365 } },
            { (char)1702, new char[] { (char)64366,(char)64367,(char)64368,(char)64369 } },
            { (char)1668, new char[] { (char)64370,(char)64371,(char)64372,(char)64373 } },
            { (char)1667, new char[] { (char)64374,(char)64375,(char)64376,(char)64377 } },
            { (char)1670, new char[] { (char)64378,(char)64379,(char)64380,(char)64381 } },
            { (char)1671, new char[] { (char)64382,(char)64383,(char)64384,(char)64385 } },
            { (char)1677, new char[] { (char)64386,(char)64387,(char)0,(char)0 } },
            { (char)1676, new char[] { (char)64388,(char)64389,(char)0,(char)0 } },
            { (char)1678, new char[] { (char)64390,(char)64391,(char)0,(char)0 } },
            { (char)1672, new char[] { (char)64392,(char)64393,(char)0,(char)0 } },
            { (char)1688, new char[] { (char)64394,(char)64395,(char)0,(char)0 } },
            { (char)1681, new char[] { (char)64396,(char)64397,(char)0,(char)0 } },
            { (char)1705, new char[] { (char)64398,(char)64399,(char)64400,(char)64401 } },
            { (char)1711, new char[] { (char)64402,(char)64403,(char)64404,(char)64405 } },
            { (char)1715, new char[] { (char)64406,(char)64407,(char)64408,(char)64409 } },
            { (char)1713, new char[] { (char)64410,(char)64411,(char)64412,(char)64413 } },
            { (char)1722, new char[] { (char)64414,(char)64415,(char)0,(char)0 } },
            { (char)1723, new char[] { (char)64416,(char)64417,(char)64418,(char)64419 } },
            { (char)1728, new char[] { (char)64420,(char)64421,(char)0,(char)0 } },
            { (char)1729, new char[] { (char)64422,(char)64423,(char)64424,(char)64425 } },
            { (char)1726, new char[] { (char)64426,(char)64427,(char)64428,(char)64429 } },
            { (char)1746, new char[] { (char)64430,(char)64431,(char)0,(char)0 } },
            { (char)1747, new char[] { (char)64432,(char)64433,(char)0,(char)0 } },
            { (char)1709, new char[] { (char)64467,(char)64468,(char)64469,(char)64470 } },
            { (char)1735, new char[] { (char)64471,(char)64472,(char)0,(char)0 } },
            { (char)1734, new char[] { (char)64473,(char)64474,(char)0,(char)0 } },
            { (char)1736, new char[] { (char)64475,(char)64476,(char)0,(char)0 } },
            { (char)1655, new char[] { (char)64477,(char)0,(char)0,(char)0 } },
            { (char)1739, new char[] { (char)64478,(char)64479,(char)0,(char)0 } },
            { (char)1733, new char[] { (char)64480,(char)64481,(char)0,(char)0 } },
            { (char)1737, new char[] { (char)64482,(char)64483,(char)0,(char)0 } },
            { (char)1744, new char[] { (char)64484,(char)64485,(char)64486,(char)64487 } },
            { (char)1609, new char[] { (char)65263,(char)65264,(char)64488,(char)64489 } },
            { (char)1740, new char[] { (char)64508,(char)64509,(char)64510,(char)64511 } },
            { (char)1569, new char[] { (char)65152,(char)0,(char)0,(char)0 } },
            { (char)1570, new char[] { (char)65153,(char)65154,(char)0,(char)0 } },
            { (char)1571, new char[] { (char)65155,(char)65156,(char)0,(char)0 } },
            { (char)1572, new char[] { (char)65157,(char)65158,(char)0,(char)0 } },
            { (char)1573, new char[] { (char)65159,(char)65160,(char)0,(char)0 } },
            { (char)1574, new char[] { (char)65161,(char)65162,(char)65163,(char)65164 } },
            { (char)1575, new char[] { (char)65165,(char)65166,(char)0,(char)0 } },
            { (char)1576, new char[] { (char)65167,(char)65168,(char)65169,(char)65170 } },
            { (char)1577, new char[] { (char)65171,(char)65172,(char)0,(char)0 } },
            { (char)1578, new char[] { (char)65173,(char)65174,(char)65175,(char)65176 } },
            { (char)1579, new char[] { (char)65177,(char)65178,(char)65179,(char)65180 } },
            { (char)1580, new char[] { (char)65181,(char)65182,(char)65183,(char)65184 } },
            { (char)1581, new char[] { (char)65185,(char)65186,(char)65187,(char)65188 } },
            { (char)1582, new char[] { (char)65189,(char)65190,(char)65191,(char)65192 } },
            { (char)1583, new char[] { (char)65193,(char)65194,(char)0,(char)0 } },
            { (char)1584, new char[] { (char)65195,(char)65196,(char)0,(char)0 } },
            { (char)1585, new char[] { (char)65197,(char)65198,(char)0,(char)0 } },
            { (char)1586, new char[] { (char)65199,(char)65200,(char)0,(char)0 } },
            { (char)1587, new char[] { (char)65201,(char)65202,(char)65203,(char)65204 } },
            { (char)1588, new char[] { (char)65205,(char)65206,(char)65207,(char)65208 } },
            { (char)1589, new char[] { (char)65209,(char)65210,(char)65211,(char)65212 } },
            { (char)1590, new char[] { (char)65213,(char)65214,(char)65215,(char)65216 } },
            { (char)1591, new char[] { (char)65217,(char)65218,(char)65219,(char)65220 } },
            { (char)1592, new char[] { (char)65221,(char)65222,(char)65223,(char)65224 } },
            { (char)1593, new char[] { (char)65225,(char)65226,(char)65227,(char)65228 } },
            { (char)1594, new char[] { (char)65229,(char)65230,(char)65231,(char)65232 } },
            { (char)1601, new char[] { (char)65233,(char)65234,(char)65235,(char)65236 } },
            { (char)1602, new char[] { (char)65237,(char)65238,(char)65239,(char)65240 } },
            { (char)1603, new char[] { (char)65241,(char)65242,(char)65243,(char)65244 } },
            { (char)1604, new char[] { (char)65245,(char)65246,(char)65247,(char)65248 } },
            { (char)1605, new char[] { (char)65249,(char)65250,(char)65251,(char)65252 } },
            { (char)1606, new char[] { (char)65253,(char)65254,(char)65255,(char)65256 } },
            { (char)1607, new char[] { (char)65257,(char)65258,(char)65259,(char)65260 } },
            { (char)1608, new char[] { (char)65261,(char)65262,(char)0,(char)0 } },
            { (char)1610, new char[] { (char)65265,(char)65266,(char)65267,(char)65268 } },
        };
        public static string Translate(string value)
        {
            if (!Arabic || string.IsNullOrEmpty(value)) return value;
            if (Translations.TryGetValue(value, out var translated)) return translated;
            var lines = value.Split('\n');
            for (var i = 0; i < lines.Length; i++) lines[i] = TranslateLine(lines[i]);
            return string.Join("\n",lines);
        }

        public static bool ContainsArabic(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            for (var i = 0; i < value.Length; i++)
            {
                var codePoint = char.IsHighSurrogate(value[i]) && i + 1 < value.Length
                    && char.IsLowSurrogate(value[i + 1])
                    ? char.ConvertToUtf32(value[i], value[++i])
                    : value[i];
                if (IsArabicCodePoint(codePoint)) return true;
            }
            return false;
        }
        private static readonly Dictionary<string, string> AdditionalTranslations = new Dictionary<string, string>
        {
            { "YOUR NAME", "اسمك" }, { "CREATE ROOM", "إنشاء غرفة" },
            { "JOIN ROOM", "انضمام لغرفة" }, { "LEAVE ROOM", "مغادرة الغرفة" },
            { "DRAW CARD", "اسحب ورقة" }, { "END TURN", "أنه الدور" },
            { "CALL ALZHEIMER", "أعلن ألزهايمر" }, { "ACTIVATE ABILITY", "فعّل القدرة" },
            { "THROW SELECTED CARD", "ارم الورقة المحددة" },
            { "Deck count (1-4)", "عدد الرزم (1-4)" }, { "Max players (2-10)", "عدد اللاعبين (2-10)" },
            { "Sound volume", "مستوى الصوت" }, { "Vibration", "الاهتزاز" },
            { "Room closed", "أُغلقت الغرفة" }, { "Action rejected", "رُفض الإجراء" },
            { "Check your details", "تحقق من البيانات" }, { "Unable to continue", "تعذر المتابعة" },
            { "Tap outside to close", "اضغط خارج النافذة للإغلاق" },
            { "Connecting automatically. Retrying when the server is available...", "جار الاتصال تلقائياً. ستتم إعادة المحاولة عند توفر الخادم..." },
            { "Deck count must be 1-4.", "يجب أن يكون عدد الرزم بين 1 و4." },
            { "Max players must be 2-10.", "يجب أن يكون عدد اللاعبين بين 2 و10." },
            { "Display name must be 1-24 characters.", "يجب أن يكون الاسم بين حرف واحد و24 حرفاً." },
            { "Enter a 6-digit room code.", "أدخل رمز غرفة من ستة أرقام." },
            { "Leaving room?", "جار مغادرة الغرفة..." },
            { "The active match ended because a player disconnected.", "انتهت المباراة بسبب انقطاع اتصال أحد اللاعبين." },
            { "Your cards stay hidden.", "تبقى أوراقك مخفية." },
            { "Choose two cards to peek at. Remember them.", "اختر ورقتين للاطلاع عليهما وتذكرهما." },
            { "Draw a card to begin your turn.", "اسحب ورقة لبدء دورك." },
            { "View your draw, then keep it or discard it.", "شاهد ورقتك ثم احتفظ بها أو ارمها." },
            { "Choose a target for your special card.", "اختر هدفاً لقدرة ورقتك." },
            { "End your turn, or call Alzheimer.", "أنه دورك أو أعلن ألزهايمر." },
            { "Drag a hand card onto the discard pile, or choose Done.", "اسحب ورقة إلى رزمة المهملات أو اختر انتهيت." },
            { "One last turn. Reactions are closed.", "دور أخير. الرمي مغلق." },
            { "Round complete. Compare your scores.", "اكتملت الجولة. قارن النقاط." },
            { "Waiting for the next turn.", "بانتظار الدور التالي." },
            { "Two cards selected. Confirm private peek.", "تم تحديد ورقتين. أكد الاطلاع الخاص." },
            { "Select exactly two card positions.", "حدد موضعين للأوراق." },
            { "Select exactly two distinct card positions.", "حدد موضعين مختلفين للأوراق." },
            { "Select a hand position to replace.", "حدد الورقة التي تريد استبدالها." },
            { "Ability deadline expired. Waiting for server.", "انتهت مهلة القدرة. بانتظار الخادم." },
            { "Room closed. Leave the table to create or join another room.", "أُغلقت الغرفة. غادر الطاولة لإنشاء غرفة أخرى أو الانضمام إليها." },
            { "The match is unavailable. Leave the table and join a new room once connected.", "المباراة غير متاحة. غادر الطاولة وانضم إلى غرفة جديدة بعد الاتصال." },
            { "Reveal and view your drawn card before resolving it.", "اكشف الورقة المسحوبة وشاهدها قبل حسمها." },
            { "Reveal and view your ability card before resolving it.", "اكشف ورقة القدرة وشاهدها قبل حسمها." },
            { "Network manager is unavailable.", "الاتصال بالشبكة غير متاح." },
            { "Alzheimer called", "تم إعلان ألزهايمر" },
            { "None", "لا أحد" }, { "none", "لا أحد" },
            { "draw pile exhausted", "نفدت رزمة السحب" }, { "final turns completed", "اكتملت الأدوار الأخيرة" },
            { "Ability: closing", "القدرة: جار الإغلاق" }, { "Timer: --", "المؤقت: --" },
            { "Reaction: --", "الرمي: --" },
        };
        private static readonly string[,] Templates =
        {
            { @"Round (\d+)   /   Final turn · (.+)", "الجولة $1   /   الدور الأخير · $2" },
            { @"Round (\d+)   /   (.+)'s turn", "الجولة $1   /   دور $2" },
            { @"Room (\d+)  \|  (\d+/\d+)  \|  (\d+) deck\(s\)", "الغرفة $1  |  $2  |  الرزم $3" },
            { @"Waiting for (.+)\.", "بانتظار $1." },
            { @"Card (\d+) selected", "تم تحديد الورقة $1" },
            { @"Ability: (\d+)s", "القدرة: $1 ث" },
            { @"Reaction: (\d+)s \| (.+)", "الرمي: $1 ث | $2" },
            { @"Reaction: closing \| (.+)", "الرمي: جار الإغلاق | $1" },
            { @"Match rank (.+) or (.+)", "طابق الرتبة $1 أو $2" },
            { @"Match rank (.+)", "طابق الرتبة $1" },
            { @"Caller: (.+)", "المنادي: $1" },
            { @"Final-turn order: (.+)", "ترتيب الأدوار الأخيرة: $1" },
            { @"Final-turn queue: (.+)", "ترتيب الأدوار الأخيرة: $1" },
            { @"Final turns: (.+)", "الأدوار الأخيرة: $1" },
            { @"Match winners: (.+)", "الفائزون بالمباراة: $1" },
            { @"ROUND (\d+) COMPLETE - (.+)", "اكتملت الجولة $1 - $2" },
            { @"Drawn card: (.+)", "الورقة المسحوبة: $1" },
            { @"Server rejected action: (.+)", "رفض الخادم الإجراء: $1" },
            { @"Your card (\d+) \? (.+) card (\d+)", "ورقتك $1 ↔ ورقة $3 لدى $2" },
            { @"(.+) \? empty hand", "$1 — يد فارغة" },
            { @"(.+) \? not provided", "$1 — غير متاحة" },
            { @"(.+) called Alzheimer\. Final turns are now in progress\.", "$1 أعلن ألزهايمر. بدأت الأدوار الأخيرة." },
            { @"(\d+) cards · (\d+) pts(.*)", "$1 أوراق · $2 نقاط$3" },
            { @"Connection failed: (.+)", "فشل الاتصال: $1" },
            { @"Reconnection failed: (.+)", "فشلت إعادة الاتصال: $1" },
            { @"Protocol error: (.+)", "خطأ في البروتوكول: $1" },
        };
        private static string TranslateLine(string value)
        {
            if (Translations.TryGetValue(value, out var translated) || AdditionalTranslations.TryGetValue(value, out translated)) return translated;
            foreach (var label in new[] { "Sound", "Vibration", "Reduced motion" })
            {
                if (value == label + " · ON") return TranslateLine(label) + " · مفعّل";
                if (value == label + " · OFF") return TranslateLine(label) + " · متوقف";
            }
            var separator = value.IndexOf(" | Caller: ", StringComparison.Ordinal);
            if (separator >= 0) return TranslateLine(value.Substring(0, separator)) + " | المنادي: " + value.Substring(separator + 11);
            if (value.StartsWith("Reaction: ", StringComparison.Ordinal))
            {
                separator = value.IndexOf(" | ", StringComparison.Ordinal);
                if (separator >= 0) value = value.Substring(0, separator + 3) + TranslateLine(value.Substring(separator + 3));
            }
            for (var i = 0; i < Templates.GetLength(0); i++)
            {
                var match = System.Text.RegularExpressions.Regex.Match(value, @"\A" + Templates[i, 0] + @"\z");
                if (match.Success)
                {
                    var result = match.Result(Templates[i, 1]);
                    if (value.StartsWith("ROUND ", StringComparison.Ordinal))
                        result = result.Replace("draw pile exhausted", TranslateLine("draw pile exhausted")).Replace("final turns completed", TranslateLine("final turns completed"));
                    return result;
                }
            }
            return value;
        }
        private enum BidiClass { L, R, AL, EN, AN, ES, ET, CS, NSM, ON, WS, S, BN }

        private sealed class BidiUnit
        {
            public int CodePoint;
            public int SourceCodePoint;
            public BidiClass OriginalClass;
            public BidiClass ResolvedClass;
            public int Level;
        }

        // Legacy uGUI Text does not apply the Unicode Bidirectional Algorithm itself.
        // Keep localization and user data logical; prepare a separate visual string here.
        public static string Shape(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            var lines = value.Split('\n');
            for (var i = 0; i < lines.Length; i++)
                lines[i] = ShapeParagraph(lines[i]);
            return string.Join("\n", lines);
        }

        private static string ShapeParagraph(string source)
        {
            var units = new List<BidiUnit>(source.Length);
            for (var i = 0; i < source.Length; i++)
            {
                var codePoint = char.IsHighSurrogate(source[i]) && i + 1 < source.Length
                    && char.IsLowSurrogate(source[i + 1])
                    ? char.ConvertToUtf32(source[i], source[++i])
                    : source[i];
                var bidiClass = GetBidiClass(codePoint);
                units.Add(new BidiUnit
                {
                    CodePoint = codePoint,
                    SourceCodePoint = codePoint,
                    OriginalClass = bidiClass,
                    ResolvedClass = bidiClass,
                    Level = 1
                });
            }

            var hasArabic = false;
            for (var i = 0; i < units.Count; i++)
                if (IsArabicCodePoint(units[i].CodePoint)) { hasArabic = true; break; }
            if (!hasArabic) return source;

            ShapeArabicLetters(units);
            ResolveWeakTypes(units);
            ResolvePairedBrackets(units);
            ResolveNeutralTypes(units);
            ResolveImplicitLevels(units);
            ReorderVisual(units);

            var visual = new StringBuilder(source.Length);
            foreach (var unit in units)
            {
                var codePoint = (unit.Level & 1) != 0 ? Mirror(unit.CodePoint) : unit.CodePoint;
                visual.Append(char.ConvertFromUtf32(codePoint));
            }
            return visual.ToString();
        }

        private static void ShapeArabicLetters(List<BidiUnit> units)
        {
            for (var i = 0; i < units.Count; i++)
            {
                var current = units[i];
                if (current.CodePoint > char.MaxValue
                    || !Forms.TryGetValue((char)current.SourceCodePoint, out var forms))
                    continue;

                var previous = PreviousJoiningLetter(units, i - 1);
                var next = NextJoiningLetter(units, i + 1);
                var joinsPrevious = previous >= 0
                    && Forms.TryGetValue((char)units[previous].SourceCodePoint, out var previousForms)
                    && previousForms[2] != 0 && forms[1] != 0;
                var joinsNext = next >= 0
                    && Forms.TryGetValue((char)units[next].SourceCodePoint, out var nextForms)
                    && forms[2] != 0 && nextForms[1] != 0;
                var form = forms[joinsPrevious ? (joinsNext ? 3 : 1) : (joinsNext ? 2 : 0)];
                if (form != 0) current.CodePoint = form;
            }
        }

        private static int PreviousJoiningLetter(List<BidiUnit> units, int index)
        {
            while (index >= 0 && units[index].OriginalClass == BidiClass.NSM) index--;
            return index;
        }

        private static int NextJoiningLetter(List<BidiUnit> units, int index)
        {
            while (index < units.Count && units[index].OriginalClass == BidiClass.NSM) index++;
            return index < units.Count ? index : -1;
        }

        private static void ResolveWeakTypes(List<BidiUnit> units)
        {
            var previous = BidiClass.R;
            for (var i = 0; i < units.Count; i++)
            {
                if (units[i].ResolvedClass == BidiClass.NSM)
                    units[i].ResolvedClass = previous;
                else if (units[i].ResolvedClass != BidiClass.BN)
                    previous = units[i].ResolvedClass;
            }

            var lastStrong = BidiClass.R;
            for (var i = 0; i < units.Count; i++)
            {
                var type = units[i].ResolvedClass;
                if (type == BidiClass.EN && lastStrong == BidiClass.AL)
                    units[i].ResolvedClass = BidiClass.AN;
                if (type == BidiClass.L || type == BidiClass.R || type == BidiClass.AL)
                    lastStrong = type;
            }

            for (var i = 0; i < units.Count; i++)
                if (units[i].ResolvedClass == BidiClass.AL)
                    units[i].ResolvedClass = BidiClass.R;

            for (var i = 1; i + 1 < units.Count; i++)
            {
                var left = units[i - 1].ResolvedClass;
                var right = units[i + 1].ResolvedClass;
                var type = units[i].ResolvedClass;
                if (type == BidiClass.ES && IsNumericType(left) && IsNumericType(right))
                    units[i].ResolvedClass = left;
                else if (type == BidiClass.CS && left == right && (left == BidiClass.EN || left == BidiClass.AN))
                    units[i].ResolvedClass = left;
            }

            for (var i = 0; i < units.Count;)
            {
                if (units[i].ResolvedClass != BidiClass.ET) { i++; continue; }
                var start = i;
                while (i < units.Count && units[i].ResolvedClass == BidiClass.ET) i++;
                var adjacentNumberType = start > 0 && IsNumericType(units[start - 1].ResolvedClass)
                    ? units[start - 1].ResolvedClass
                    : i < units.Count && IsNumericType(units[i].ResolvedClass)
                        ? units[i].ResolvedClass
                        : BidiClass.ON;
                if (IsNumericType(adjacentNumberType))
                    for (var j = start; j < i; j++) units[j].ResolvedClass = adjacentNumberType;
            }

            for (var i = 0; i < units.Count; i++)
                if (units[i].ResolvedClass == BidiClass.ES
                    || units[i].ResolvedClass == BidiClass.ET
                    || units[i].ResolvedClass == BidiClass.CS)
                    units[i].ResolvedClass = BidiClass.ON;

            lastStrong = BidiClass.R;
            for (var i = 0; i < units.Count; i++)
            {
                if (units[i].ResolvedClass == BidiClass.EN && lastStrong == BidiClass.L)
                    units[i].ResolvedClass = BidiClass.L;
                if (units[i].ResolvedClass == BidiClass.L || units[i].ResolvedClass == BidiClass.R)
                    lastStrong = units[i].ResolvedClass;
            }
        }

        private static bool IsNumericType(BidiClass type)
        {
            return type == BidiClass.EN || type == BidiClass.AN;
        }

        private static void ResolvePairedBrackets(List<BidiUnit> units)
        {
            var openings = new List<int>();
            for (var i = 0; i < units.Count; i++)
            {
                if (!TryGetBracket(units[i].CodePoint, out var paired, out var opening)) continue;
                if (opening)
                {
                    openings.Add(i);
                    continue;
                }

                for (var j = openings.Count - 1; j >= 0; j--)
                {
                    var openIndex = openings[j];
                    if (!TryGetBracket(units[openIndex].CodePoint, out var openPair, out _)
                        || openPair != units[i].CodePoint)
                        continue;

                    openings.RemoveRange(j, openings.Count - j);
                    var embedding = (units[openIndex].Level & 1) == 0 ? BidiClass.L : BidiClass.R;
                    var opposite = embedding == BidiClass.L ? BidiClass.R : BidiClass.L;
                    var containsEmbedding = false;
                    var containsOpposite = false;
                    for (var k = openIndex + 1; k < i; k++)
                    {
                        var type = StrongForBrackets(units[k].ResolvedClass);
                        containsEmbedding |= type == embedding;
                        containsOpposite |= type == opposite;
                    }

                    var resolved = embedding;
                    if (!containsEmbedding && containsOpposite)
                    {
                        var preceding = embedding;
                        for (var k = openIndex - 1; k >= 0; k--)
                        {
                            var type = StrongForBrackets(units[k].ResolvedClass);
                            if (type == BidiClass.L || type == BidiClass.R)
                            {
                                preceding = type;
                                break;
                            }
                        }
                        if (preceding == opposite) resolved = opposite;
                    }
                    units[openIndex].ResolvedClass = resolved;
                    units[i].ResolvedClass = resolved;
                    break;
                }
            }
        }

        private static BidiClass StrongForBrackets(BidiClass type)
        {
            if (type == BidiClass.AL || type == BidiClass.EN || type == BidiClass.AN)
                return BidiClass.R;
            return type;
        }

        private static void ResolveNeutralTypes(List<BidiUnit> units)
        {
            for (var i = 0; i < units.Count;)
            {
                if (!IsNeutral(units[i].ResolvedClass)) { i++; continue; }
                var start = i;
                while (i < units.Count && IsNeutral(units[i].ResolvedClass)) i++;
                var before = StrongForBrackets(start == 0 ? BidiClass.R : units[start - 1].ResolvedClass);
                var after = StrongForBrackets(i == units.Count ? BidiClass.R : units[i].ResolvedClass);
                var embedding = (units[start].Level & 1) == 0 ? BidiClass.L : BidiClass.R;
                var resolved = before == after ? before : embedding;
                for (var j = start; j < i; j++) units[j].ResolvedClass = resolved;
            }
        }

        private static bool IsNeutral(BidiClass type)
        {
            return type == BidiClass.ON || type == BidiClass.WS
                || type == BidiClass.S || type == BidiClass.BN;
        }

        private static void ResolveImplicitLevels(List<BidiUnit> units)
        {
            foreach (var unit in units)
            {
                if ((unit.Level & 1) != 0)
                    unit.Level += unit.ResolvedClass == BidiClass.L
                        || unit.ResolvedClass == BidiClass.EN
                        || unit.ResolvedClass == BidiClass.AN ? 1 : 0;
                else if (unit.ResolvedClass == BidiClass.R)
                    unit.Level += 1;
                else if (unit.ResolvedClass == BidiClass.EN || unit.ResolvedClass == BidiClass.AN)
                    unit.Level += 2;
            }
        }

        private static void ReorderVisual(List<BidiUnit> units)
        {
            var maximum = 1;
            foreach (var unit in units) if (unit.Level > maximum) maximum = unit.Level;
            for (var level = maximum; level >= 1; level--)
            {
                for (var start = 0; start < units.Count;)
                {
                    if (units[start].Level < level) { start++; continue; }
                    var end = start + 1;
                    while (end < units.Count && units[end].Level >= level) end++;
                    units.Reverse(start, end - start);
                    start = end;
                }
            }
        }

        private static BidiClass GetBidiClass(int codePoint)
        {
            if (codePoint >= 0x0660 && codePoint <= 0x0669
                || codePoint >= 0x06F0 && codePoint <= 0x06F9)
                return BidiClass.AN;
            if (codePoint >= '0' && codePoint <= '9'
                || codePoint >= 0xFF10 && codePoint <= 0xFF19)
                return BidiClass.EN;
            if (IsArabicCodePoint(codePoint)) return BidiClass.AL;
            if (codePoint >= 0x0590 && codePoint <= 0x05FF
                || codePoint >= 0x07C0 && codePoint <= 0x085F
                || codePoint >= 0xFB1D && codePoint <= 0xFB4F)
                return BidiClass.R;

            var character = char.ConvertFromUtf32(codePoint);
            var category = CharUnicodeInfo.GetUnicodeCategory(character, 0);
            if (category == UnicodeCategory.NonSpacingMark
                || category == UnicodeCategory.EnclosingMark
                || category == UnicodeCategory.SpacingCombiningMark)
                return BidiClass.NSM;
            if (category == UnicodeCategory.SpaceSeparator
                || category == UnicodeCategory.LineSeparator
                || category == UnicodeCategory.ParagraphSeparator)
                return BidiClass.WS;
            if (category == UnicodeCategory.UppercaseLetter
                || category == UnicodeCategory.LowercaseLetter
                || category == UnicodeCategory.TitlecaseLetter
                || category == UnicodeCategory.ModifierLetter
                || category == UnicodeCategory.OtherLetter)
                return BidiClass.L;
            if (codePoint == '+' || codePoint == '-'
                || codePoint == 0x2212 || codePoint == 0x207A || codePoint == 0x207B)
                return BidiClass.ES;
            if (codePoint == ',' || codePoint == '.' || codePoint == ':' || codePoint == '/'
                || codePoint == 0x060C || codePoint == 0x066B || codePoint == 0x066C)
                return BidiClass.CS;
            if (codePoint == '%' || codePoint == 0x2030 || codePoint == 0x2031
                || codePoint == '#' || codePoint == '$' || codePoint == 0x00A2
                || codePoint == 0x00A3 || codePoint == 0x00A5 || codePoint == 0x20AC)
                return BidiClass.ET;
            if (category == UnicodeCategory.Control || category == UnicodeCategory.Format)
                return BidiClass.BN;
            return BidiClass.ON;
        }

        private static bool IsArabicCodePoint(int codePoint)
        {
            return codePoint >= 0x0600 && codePoint <= 0x06FF
                || codePoint >= 0x0750 && codePoint <= 0x077F
                || codePoint >= 0x0870 && codePoint <= 0x089F
                || codePoint >= 0x08A0 && codePoint <= 0x08FF
                || codePoint >= 0xFB50 && codePoint <= 0xFDFF
                || codePoint >= 0xFE70 && codePoint <= 0xFEFF
                || codePoint >= 0x1EE00 && codePoint <= 0x1EEFF;
        }

        private static bool TryGetBracket(int codePoint, out int paired, out bool opening)
        {
            switch (codePoint)
            {
                case '(': paired = ')'; opening = true; return true;
                case ')': paired = '('; opening = false; return true;
                case '[': paired = ']'; opening = true; return true;
                case ']': paired = '['; opening = false; return true;
                case '{': paired = '}'; opening = true; return true;
                case '}': paired = '{'; opening = false; return true;
                case '<': paired = '>'; opening = true; return true;
                case '>': paired = '<'; opening = false; return true;
                case 0x00AB: paired = 0x00BB; opening = true; return true;
                case 0x00BB: paired = 0x00AB; opening = false; return true;
                case 0x2039: paired = 0x203A; opening = true; return true;
                case 0x203A: paired = 0x2039; opening = false; return true;
                case 0x2045: paired = 0x2046; opening = true; return true;
                case 0x2046: paired = 0x2045; opening = false; return true;
                case 0x207D: paired = 0x207E; opening = true; return true;
                case 0x207E: paired = 0x207D; opening = false; return true;
                case 0x208D: paired = 0x208E; opening = true; return true;
                case 0x208E: paired = 0x208D; opening = false; return true;
                case 0x2308: paired = 0x2309; opening = true; return true;
                case 0x2309: paired = 0x2308; opening = false; return true;
                case 0x230A: paired = 0x230B; opening = true; return true;
                case 0x230B: paired = 0x230A; opening = false; return true;
                case 0x2329: paired = 0x232A; opening = true; return true;
                case 0x232A: paired = 0x2329; opening = false; return true;
                case 0x2768: paired = 0x2769; opening = true; return true;
                case 0x2769: paired = 0x2768; opening = false; return true;
                case 0x276A: paired = 0x276B; opening = true; return true;
                case 0x276B: paired = 0x276A; opening = false; return true;
                case 0x276C: paired = 0x276D; opening = true; return true;
                case 0x276D: paired = 0x276C; opening = false; return true;
                case 0x276E: paired = 0x276F; opening = true; return true;
                case 0x276F: paired = 0x276E; opening = false; return true;
                case 0x2770: paired = 0x2771; opening = true; return true;
                case 0x2771: paired = 0x2770; opening = false; return true;
                case 0x2772: paired = 0x2773; opening = true; return true;
                case 0x2773: paired = 0x2772; opening = false; return true;
                case 0x2774: paired = 0x2775; opening = true; return true;
                case 0x2775: paired = 0x2774; opening = false; return true;
                case 0x27E6: paired = 0x27E7; opening = true; return true;
                case 0x27E7: paired = 0x27E6; opening = false; return true;
                case 0x27E8: paired = 0x27E9; opening = true; return true;
                case 0x27E9: paired = 0x27E8; opening = false; return true;
                case 0x27EA: paired = 0x27EB; opening = true; return true;
                case 0x27EB: paired = 0x27EA; opening = false; return true;
                case 0x27EC: paired = 0x27ED; opening = true; return true;
                case 0x27ED: paired = 0x27EC; opening = false; return true;
                case 0x27EE: paired = 0x27EF; opening = true; return true;
                case 0x27EF: paired = 0x27EE; opening = false; return true;
                case 0x2983: paired = 0x2984; opening = true; return true;
                case 0x2984: paired = 0x2983; opening = false; return true;
                case 0x2985: paired = 0x2986; opening = true; return true;
                case 0x2986: paired = 0x2985; opening = false; return true;
                case 0x2987: paired = 0x2988; opening = true; return true;
                case 0x2988: paired = 0x2987; opening = false; return true;
                case 0x2989: paired = 0x298A; opening = true; return true;
                case 0x298A: paired = 0x2989; opening = false; return true;
                case 0x3008: paired = 0x3009; opening = true; return true;
                case 0x3009: paired = 0x3008; opening = false; return true;
                case 0x300A: paired = 0x300B; opening = true; return true;
                case 0x300B: paired = 0x300A; opening = false; return true;
                case 0x300C: paired = 0x300D; opening = true; return true;
                case 0x300D: paired = 0x300C; opening = false; return true;
                case 0x300E: paired = 0x300F; opening = true; return true;
                case 0x300F: paired = 0x300E; opening = false; return true;
                case 0x3010: paired = 0x3011; opening = true; return true;
                case 0x3011: paired = 0x3010; opening = false; return true;
                case 0x3014: paired = 0x3015; opening = true; return true;
                case 0x3015: paired = 0x3014; opening = false; return true;
                case 0x3016: paired = 0x3017; opening = true; return true;
                case 0x3017: paired = 0x3016; opening = false; return true;
                case 0x3018: paired = 0x3019; opening = true; return true;
                case 0x3019: paired = 0x3018; opening = false; return true;
                case 0x301A: paired = 0x301B; opening = true; return true;
                case 0x301B: paired = 0x301A; opening = false; return true;
                case 0xFF08: paired = 0xFF09; opening = true; return true;
                case 0xFF09: paired = 0xFF08; opening = false; return true;
                case 0xFF3B: paired = 0xFF3D; opening = true; return true;
                case 0xFF3D: paired = 0xFF3B; opening = false; return true;
                case 0xFF5B: paired = 0xFF5D; opening = true; return true;
                case 0xFF5D: paired = 0xFF5B; opening = false; return true;
                default: paired = 0; opening = false; return false;
            }
        }

        private static int Mirror(int codePoint)
        {
            return TryGetBracket(codePoint, out var paired, out _) ? paired : codePoint;
        }
    }
}
