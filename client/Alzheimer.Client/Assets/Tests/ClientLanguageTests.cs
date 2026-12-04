using Alzheimer.Client.UI;
using NUnit.Framework;
using UnityEngine;

public class ClientLanguageTests
{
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
}
