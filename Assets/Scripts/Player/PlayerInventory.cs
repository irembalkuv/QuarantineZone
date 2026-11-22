using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineZone
{
    /// <summary>
    /// Simple counted inventory (GDD loot table): bandages, throwables, notes.
    /// H uses a bandage (+25 health).
    /// </summary>
    [System.Serializable]
    public class NoteEntry { public string title; [TextArea(4, 20)] public string text; }

    public class PlayerInventory : MonoBehaviour
    {
        public int bandages;
        public int bottles;
        public int cans;
        public int batteries;
        public bool hasMarketKey;
        public bool hasStorageKey;
        public List<NoteEntry> notes = new List<NoteEntry>();
        public int notesFound { get { return notes.Count; } }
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

        public void UseBattery()
        {
            var light = GetComponentInChildren<Flashlight>();
            if (batteries <= 0) { if (hud) hud.ShowMessage("No batteries"); return; }
            if (light != null && light.Recharge(light.maxBattery)) { batteries--; if (hud) hud.ShowMessage("Flashlight recharged"); }
            else if (hud) hud.ShowMessage("Flashlight battery is full");
        }

        public void AddNote(string title, string text)
        {
            foreach (var n in notes) if (n.title == title) return;
            notes.Add(new NoteEntry { title = title, text = text });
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
