using UnityEngine;
using UnityEngine.SceneManagement;

namespace Umbral.Presentation.Bootstrap
{
    /// <summary>
    /// Plays the THARVOK intro once, after the native Unity splash, then loads the menu.
    /// Returning from battle or the tavern loads MainMenu directly and does not replay it.
    /// </summary>
    public sealed class AppBootstrap : MonoBehaviour
    {
        [SerializeField] string firstScene = "MainMenu";

        static bool _introPlayed;
        bool _entered;

        void Awake()
        {
            UnityEngine.Application.runInBackground = true;
            var existing = FindObjectsByType<AppBootstrap>(FindObjectsSortMode.None);
            if (existing.Length > 1)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            BrandIntro intro = GetComponent<BrandIntro>();
            if (intro == null || _introPlayed)
            {
                EnterMenu();
                return;
            }

            _introPlayed = true;
            intro.Begin(EnterMenu);
        }

        void EnterMenu()
        {
            if (_entered)
                return;
            _entered = true;
            SceneManager.LoadSceneAsync(firstScene);
        }
    }
}
