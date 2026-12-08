using Alzheimer.Client.UI;
using NUnit.Framework;
using UnityEngine;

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
}
