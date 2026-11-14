#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace QuarantineZone.EditorTools
{
    /// <summary>Developer helper for testing: fills the inventory while in Play mode.</summary>
    public static class QZDebugTools
    {
        [MenuItem("Quarantine Zone/Debug - Give Test Items (Play mode)")]
        public static void GiveItems()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[QZ] Enter Play mode first."); return; }
            var inv = Object.FindAnyObjectByType<PlayerInventory>();
            if (inv == null) return;
            inv.bandages = 2; inv.bottles = 2; inv.cans = 1; inv.batteries = 1;
            foreach (var p in Object.FindObjectsByType<Pickup>())
                if (p.type == PickupType.Note) inv.AddNote(p.noteTitle, p.noteText);
            Debug.Log("[QZ] Test items added.");
        }
    }
}
#endif
