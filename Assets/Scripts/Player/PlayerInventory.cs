using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    /// <summary>
    /// Simple counted inventory (GDD loot table): bandages, throwables, notes.
    /// H uses a bandage (+25 health).
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        public int bandages;
        public int bottles;
        public int cans;
        public int notesFound;
        public float bandageHeal = 25f;

        PlayerHealth health;
        GameHUD hud;

        void Awake()
        {
            health = GetComponent<PlayerHealth>();
        }

        void Start()
        {
            hud = FindAnyObjectByType<GameHUD>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || Time.timeScale == 0f) return;
            if (kb.hKey.wasPressedThisFrame) UseBandage();
        }

        public void UseBandage()
        {
            if (bandages <= 0) { if (hud) hud.ShowMessage("No bandages"); return; }
            if (health.Heal(bandageHeal))
            {
                bandages--;
                if (hud) hud.ShowMessage("Used bandage  +" + bandageHeal + " HP");
            }
            else if (hud) hud.ShowMessage("Health is full");
        }

        public int Throwables { get { return bottles + cans; } }

        /// <summary>Removes one throwable. Returns true if it was a bottle (breaks), false if a can.</summary>
        public bool TakeThrowable(out bool isBottle)
        {
            isBottle = false;
            if (bottles > 0) { bottles--; isBottle = true; return true; }
            if (cans > 0) { cans--; return true; }
            return false;
        }
    }
}
