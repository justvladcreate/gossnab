using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gossnab.EditorTools
{
    public static class GossnabPlayTest
    {
        private static double _start;
        private static bool _started;

        [MenuItem("Gossnab/Play Test")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            _start = EditorApplication.timeSinceStartup;
            _started = true;
            EditorApplication.isPlaying = true;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Debug.Log("PLAYTEST: entering play mode");
        }

        private static void Tick()
        {
            if (!_started) return;
            double elapsed = EditorApplication.timeSinceStartup - _start;
            if (!EditorApplication.isPlaying && elapsed > 2.0)
            {
                Debug.Log("PLAYTEST: left play mode");
                EditorApplication.Exit(0);
            }
            if (elapsed > 240.0)
            {
                Debug.Log("PLAYTEST: timeout");
                EditorApplication.Exit(2);
            }
        }
    }
}
