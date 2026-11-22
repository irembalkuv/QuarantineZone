using UnityEngine;

namespace QuarantineZone
{

    public enum PickupType { Bandage, PistolAmmo, Battery, Bottle, Can, Note, Key, Shotgun, ShotgunAmmo, StorageKey}


    /// <summary>A loot item on the ground (GDD loot table). Collected with E.</summary>
    public class Pickup : MonoBehaviour, IInteractable
    {
        public PickupType type;
        public int amount = 1;
        public string displayName = "Item";
        [TextArea(4, 12)] public string noteTitle;
        [TextArea(6, 20)] public string noteText;
        public AudioClip pickupClip;

        float bobOffset;
        Vector3 basePos;

        void Start()
        {
            basePos = transform.position;
            bobOffset = Random.value * 10f;
        }

        void Update()
        {
            // small idle bob so loot is easier to spot in the dark
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 2f + bobOffset) * 0.02f);
        }

        public string PromptText()
        {
            return (type == PickupType.Note ? "Read " : "Pick up ") + displayName;
        }

        public void Interact(GameObject player) { Collect(player); }

        public void Collect(GameObject player)
        {
            var inv = player.GetComponent<PlayerInventory>();
            var weapons = player.GetComponent<WeaponController>();
            var light = player.GetComponentInChildren<Flashlight>();
            var hud = FindAnyObjectByType<GameHUD>();
            string msg = null;

            switch (type)
            {
                case PickupType.Bandage: inv.bandages += amount; msg = "+" + amount + " Bandage  (H to use)"; break;
                case PickupType.PistolAmmo: weapons.AddAmmo(amount); msg = "+" + amount + " pistol rounds"; break;
                case PickupType.Battery:
                    // use it right away if the flashlight is low, otherwise keep it in the inventory
                    if (light != null && light.Battery < light.maxBattery * 0.5f) { light.Recharge(light.maxBattery); msg = "Flashlight recharged"; }
                    else { inv.batteries += amount; msg = "+1 Battery  (Tab - inventory)"; }
                    break;
                case PickupType.Bottle: inv.bottles += amount; msg = "+1 Bottle  (G to throw)"; break;
                case PickupType.Can: inv.cans += amount; msg = "+1 Can  (G to throw)"; break;
                case PickupType.Key:
                    inv.hasMarketKey = true; msg = "Found the MARKET 24 shutter key";
                    if (hud) { hud.SetObjective("Return to the supermarket and open the shutter"); hud.ShowHint("Go back to the supermarket at the end of the main street and press E at the shutter."); }
                    break;
                case PickupType.StorageKey:
                    inv.hasStorageKey = true; msg = "Found the Storage Key";
                    if (hud) { hud.SetObjective("Return to the storage"); }
                    break;
                case PickupType.Shotgun:
                    weapons.GiveShotgun(amount); msg = "Picked up the SHOTGUN  (3)  -  R reloads shell by shell";
                    if (hud) hud.ShowHint("Shotgun: devastating up close, useless far away - and the loudest thing down here.");
                    break;
                case PickupType.ShotgunAmmo:
                    weapons.AddShells(amount); msg = "+" + amount + " shotgun shells";
                    break;
                case PickupType.Note:
                    inv.AddNote(noteTitle, noteText);
                    if (hud) hud.ShowNote(noteTitle, noteText);
                    break;
            }
            if (hud && msg != null) hud.ShowMessage(msg);
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position, 0.8f);
            Destroy(gameObject);
        }
    }
}
