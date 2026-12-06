using System.Collections;
using System.IO;
using NUnit.Framework;
using Umbral.Application.Progression;
using Umbral.Presentation.Battle;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbral.Tests.PlayMode
{
    public sealed class Sprint3FlowTests
    {
        [UnityTest]
        public IEnumerator Company_AndLockedRoute_ThenAbandon_KeepsZeroXp()
        {
            UseDirectory("umbral-s3-abandon");
            yield return OpenMenu();
            GameObject.Find("CompanyButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsNotNull(GameObject.Find("CompanyBack"));
            Assert.IsNull(GameObject.Find("Company_defender"));
            GameObject.Find("CompanyBack").GetComponent<Button>().onClick.Invoke();
            yield return null;

            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject forest = GameObject.Find("Route_forest");
            Assert.IsNotNull(forest);
            forest.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);

            GameObject.Find("Route_pass").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            BattleShellController battle = Object.FindAnyObjectByType<BattleShellController>();
            Assert.IsNotNull(battle);
            battle.ConfirmAbandon();
            yield return null;
            Assert.IsNotNull(GameObject.Find("ResultTitle"));
            StringAssert.Contains("Abandono", GameObject.Find("ResultTitle").GetComponent<TMPro.TMP_Text>().text);
            Assert.AreEqual(0, Xp("defender"));
            GameObject.Find("ResultContinue").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator Defeat_ShowsResult_AndStoresXp()
        {
            UseDirectory("umbral-s3-defeat");
            yield return OpenMenu();
            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject.Find("Route_pass").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            BattleShellController battle = Object.FindAnyObjectByType<BattleShellController>();
            battle.Pump(12000);
            Assert.AreEqual("Defeat", battle.PhaseName);
            Assert.IsNotNull(GameObject.Find("ResultTitle"));
            StringAssert.Contains("Derrota", GameObject.Find("ResultTitle").GetComponent<TMPro.TMP_Text>().text);
            Assert.Greater(Xp("defender"), 0);
            GameObject.Find("ResultRepeat").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);
            Assert.AreEqual(220, Object.FindAnyObjectByType<BattleShellController>().Gold);
        }

        static IEnumerator OpenMenu()
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
        }

        static void UseDirectory(string name)
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, name);
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);
        }

        static int Xp(string unitId)
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null)
                return 0;
            for (int i = 0; i < profile.Units.Count; i++)
            {
                if (profile.Units[i].Id == unitId)
                    return profile.Units[i].Xp;
            }

            return 0;
        }
    }
}
