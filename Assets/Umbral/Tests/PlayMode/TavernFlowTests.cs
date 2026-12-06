using System.Collections;
using System.IO;
using NUnit.Framework;
using Umbral.Application.Progression;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbral.Tests.PlayMode
{
    public sealed class TavernFlowTests
    {
        [UnityTest]
        public IEnumerator Menu_RecruitsAHero_AndSpendsTenGold()
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-tavern");
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            GameObject button = GameObject.Find("TavernButton");
            Assert.IsNotNull(button);
            button.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.IsNotNull(GameObject.Find("TavernRecruit"));
            StringAssert.Contains("10", GameObject.Find("TavernPurse").GetComponent<TMPro.TMP_Text>().text);
            GameObject.Find("TavernRecruit").GetComponent<Button>().onClick.Invoke();
            yield return null;

            ProfileState profile = ProfileService.Profile;
            Assert.IsNotNull(profile);
            Assert.AreEqual(0, profile.Purse);
            Assert.AreEqual(1, profile.Heroes.Count);
            Assert.AreEqual(1, profile.Heroes[0].Level);
            Assert.IsNotNull(GameObject.Find("TavernHero_" + profile.Heroes[0].Id));
            StringAssert.Contains("0", GameObject.Find("TavernPurse").GetComponent<TMPro.TMP_Text>().text);
        }
    }
}
