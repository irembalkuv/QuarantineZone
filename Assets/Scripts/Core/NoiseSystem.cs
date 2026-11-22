using System;
using UnityEngine;

namespace QuarantineZone
{
    /// <summary>
    /// Global noise events. Footsteps, gunshots and thrown items call Emit();
    /// every enemy listens and investigates noises inside its hearing range.
    /// </summary>
    public static class NoiseSystem
    {
        public static event Action<Vector3, float> OnNoise;

        /// <param name="position">World position of the sound.</param>
        /// <param name="radius">How far (metres) the sound travels.</param>
        public static void Emit(Vector3 position, float radius)
        {
            if (OnNoise != null) OnNoise(position, radius);
        }
    }

    /// <summary>Settings and scene names shared between scenes.</summary>
    public static class GameState
    {
        public const string MainMenuScene = "Welcome";
        public const string Level1Scene = "Level1_Streets";
        public const string GameOverScene = "GameOver";
        public const string Level2Scene = "Level2_Supermarket";
        public const string Level3Scene = "Level3_Dungeon";
        public const string Level4Scene = "Level4_Laboratory";
        public const string EndingScene = "Ending";

        /// <summary>Order of the levels: Streets -> Supermarket -> Dungeon -> Laboratory -> Ending.</summary>
        public static string NextLevel(string current)
        {
            switch (current)
            {
                case Level1Scene: return Level2Scene;
                case Level2Scene: return Level3Scene;
                case Level3Scene: return Level4Scene;
                case Level4Scene: return EndingScene;
                default: return null;
            }
        }

        public static string LastLevel = Level1Scene;

        public static float MouseSensitivity
        {
            get { return PlayerPrefs.GetFloat("qz_sensitivity", 1f); }
            set { PlayerPrefs.SetFloat("qz_sensitivity", value); }
        }

        public static float MasterVolume
        {
            get { return PlayerPrefs.GetFloat("qz_volume", 0.8f); }
            set { PlayerPrefs.SetFloat("qz_volume", value); AudioListener.volume = value; }
        }

        public static void ApplySettings()
        {
            AudioListener.volume = MasterVolume;
        }
    }
}
