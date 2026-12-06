using UnityEngine;
using UnityEngine.SceneManagement;

namespace Umbral.Presentation.Bootstrap
{
    /// <summary>
    /// Loads the main menu. Combat is not started here.
    /// </summary>
    public sealed class AppBootstrap : MonoBehaviour
    {
        [SerializeField] string firstScene = "MainMenu";

        void Awake()
        {
            var existing = FindObjectsByType<AppBootstrap>(FindObjectsSortMode.None);
            if (existing.Length > 1)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            SceneManager.LoadScene(firstScene);
        }
    }
}
