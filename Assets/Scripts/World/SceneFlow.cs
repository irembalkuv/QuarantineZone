using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuarantineZone
{
    /// <summary>Scene helpers used by UI buttons.</summary>
    public static class SceneFlow
    {
        public static void Load(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
    }
}
