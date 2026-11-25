using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gossnab
{
    public static class GossnabBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            BuildGame();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BuildGame();
        }

        private static void BuildGame()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;

            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                var root = roots[i];
                if (root == null) continue;
                if (root.GetComponent<Camera>() != null || root.GetComponent<Light>() != null ||
                    root.GetComponent<AudioListener>() != null)
                {
                    root.SetActive(false);
                    Object.Destroy(root);
                }
            }

            var game = new GameObject("GOS_SNAB_GAME");
            game.AddComponent<GameManager>();
        }
    }
}
