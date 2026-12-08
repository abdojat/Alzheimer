using System.Collections;
using Alzheimer.Client.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ClientLanguageTests
{
    [Test]
    public void DynamicMessagesPreserveNamesAndLeadingZeroes()
    {
        var old = PlayerPrefs.GetString("Alzheimer.Language", "");
        try
        {
            PlayerPrefs.SetString("Alzheimer.Language", "ar");
            Assert.AreEqual("الجولة 3   /   دور Alice", ClientLanguage.Translate("Round 3   /   Alice's turn"));
            Assert.AreEqual("الغرفة 001234  |  2/4  |  الرزم 1", ClientLanguage.Translate("Room 001234  |  2/4  |  1 deck(s)"));
            Assert.AreEqual("الرمي: 12 ث | طابق الرتبة Q أو 7", ClientLanguage.Translate("Reaction: 12s | Match rank Q or 7"));
            Assert.AreEqual("الصوت · مفعّل", ClientLanguage.Translate("Sound · ON"));
            Assert.AreEqual("إنشاء غرفة", ClientLanguage.Translate("CREATE ROOM"));
            Assert.AreEqual("User123", ClientLanguage.Translate("User123"));
            PlayerPrefs.SetString("Alzheimer.Language", "en");
            Assert.AreEqual("Sound · ON", ClientLanguage.Translate("Sound · ON"));
        }
        finally
        {
            if (old == "") PlayerPrefs.DeleteKey("Alzheimer.Language");
            else PlayerPrefs.SetString("Alzheimer.Language", old);
        }
    }

    [Test]
    public void LanguageSwitchPreservesEnglishAndTranslatesArabic()
    {
        var old = PlayerPrefs.GetString("Alzheimer.Language", "");
        try
        {
            PlayerPrefs.SetString("Alzheimer.Language", "en");
            Assert.AreEqual("DRAW", ClientLanguage.Translate("DRAW"));
            ClientLanguage.Toggle();
            Assert.AreEqual("سحب", ClientLanguage.Translate("DRAW"));
            Assert.AreEqual("User123", ClientLanguage.Translate("User123"));
            Assert.AreEqual("123", ClientLanguage.Shape("123"));
            Assert.AreNotEqual("سحب", ClientLanguage.Shape("سحب"));
            ClientLanguage.Toggle();
            Assert.IsFalse(ClientLanguage.Arabic);
        }
        finally
        {
            if (old == "") PlayerPrefs.DeleteKey("Alzheimer.Language");
            else PlayerPrefs.SetString("Alzheimer.Language", old);
        }
    }

    [Test]
    public void ArabicVisualTextKeepsBracketedNumbersAndLatinRunsInOrder()
    {
        var old = PlayerPrefs.GetString("Alzheimer.Language", "");
        try
        {
            PlayerPrefs.SetString("Alzheimer.Language", "ar");
            var cases = new[]
            {
                new[] { "عدد الرزم (1-4)", "(1-4)" },
                new[] { "عدد اللاعبين (2-10)", "(2-10)" },
                new[] { "رمز الغرفة: 012345", "012345" },
                new[] { "اللاعب (Ahmed)", "(Ahmed)" },
                new[] { "اللاعب (3bdojat_14)", "(3bdojat_14)" },
                new[] { "اللاعب Alice 50%", "Alice 50%" },
                new[] { "النقاط: 100", "100" },
                new[] { "النسبة: 50%", "50%" },
                new[] { "الوقت المتبقي (30 ثانية)", "30" },
                new[] { "اللاعب أحمد [متصل]", "[" },
                new[] { "العربية / English", "English" }
            };

            foreach (var testCase in cases)
            {
                var visual = ClientLanguage.Shape(testCase[0]);
                StringAssert.Contains(testCase[1], visual, testCase[0]);
            }

            var shaped = ClientLanguage.Shape("العربية / English");
            Assert.IsTrue(ContainsArabicPresentationForm(shaped));
            StringAssert.Contains("]", ClientLanguage.Shape("اللاعب أحمد [متصل]"));
            Assert.AreEqual("عدد الرزم (1-4)", ClientLanguage.Translate("Deck count (1-4)"));
            Assert.AreEqual("تم الاتصال بالخادم.", ClientLanguage.Translate("Connected to server."));
            Assert.AreEqual("الرمي: --", ClientLanguage.Translate("Reaction: --"));
        }
        finally
        {
            if (old == "") PlayerPrefs.DeleteKey("Alzheimer.Language");
            else PlayerPrefs.SetString("Alzheimer.Language", old);
        }
    }

    [UnityTest]
    public IEnumerator RuntimeRenderingIsStableAcrossRefreshesAndLanguageChanges()
    {
        var old = PlayerPrefs.GetString("Alzheimer.Language", "");
        var logicalText = "Deck count (1-4)";
        var gameObject = new GameObject("ArabicTextRegression", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        try
        {
            PlayerPrefs.SetString("Alzheimer.Language", "ar");
            var text = gameObject.GetComponent<Text>();
            text.alignment = TextAnchor.MiddleLeft;
            text.text = logicalText;
            GameTheme.StyleText(text);
            yield return null;

            var visualText = text.text;
            Assert.AreNotEqual(logicalText, visualText);
            Assert.AreEqual(TextAnchor.MiddleRight, text.alignment);
            for (var i = 0; i < 3; i++)
            {
                yield return null;
                Assert.AreEqual(visualText, text.text);
            }

            PlayerPrefs.SetString("Alzheimer.Language", "en");
            yield return null;
            Assert.AreEqual(logicalText, text.text);
            Assert.AreEqual(TextAnchor.MiddleLeft, text.alignment);
            PlayerPrefs.SetString("Alzheimer.Language", "ar");
            yield return null;
            Assert.AreEqual(visualText, text.text);
            Assert.AreEqual(TextAnchor.MiddleRight, text.alignment);
        }
        finally
        {
            Object.Destroy(gameObject);
            if (old == "") PlayerPrefs.DeleteKey("Alzheimer.Language");
            else PlayerPrefs.SetString("Alzheimer.Language", old);
        }
    }

    [Test]
    public void TypographyUsesStaticWeightsAndArabicForMixedScriptText()
    {
        var title = GameTheme.FontFor("ALZHEIMER", true, TypographyWeight.Bold);
        var button = GameTheme.FontFor("CREATE ROOM", true, TypographyWeight.SemiBold);
        var playerName = GameTheme.FontFor("Guest", true, TypographyWeight.Medium);
        var score = GameTheme.FontFor("123", true, TypographyWeight.Bold);
        var mixedArabic = GameTheme.FontFor("مرحبا Alice 123", true, TypographyWeight.Medium);

        Assert.AreSame(GameTheme.DisplayFont, title);
        Assert.AreSame(GameTheme.ButtonFont, button);
        Assert.AreSame(GameTheme.PlayerNameFont, playerName);
        Assert.AreSame(GameTheme.ScoreFont, score);
        Assert.IsTrue(mixedArabic.HasCharacter('\u0645'));
        Assert.IsTrue(mixedArabic.HasCharacter('A'));
        Assert.IsTrue(mixedArabic.HasCharacter('1'));
        Assert.IsNotNull(GameTheme.InputFont);
        Assert.IsNotNull(GameTheme.SymbolFont);
    }

    private static bool ContainsArabicPresentationForm(string value)
    {
        foreach (var character in value)
            if (character >= '\uFB50' && character <= '\uFEFF')
                return true;
        return false;
    }
}
