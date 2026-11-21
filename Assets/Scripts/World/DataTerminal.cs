using UnityEngine;

namespace QuarantineZone
{
    /// <summary>The Project ECHO server terminal. After Voss's confession it is choice B: release the data.</summary>
    public class DataTerminal : MonoBehaviour, IInteractable
    {
        public LabLockdown lockdown;
        public AudioClip deniedClip, uploadClip;

        public string PromptText()
        {
            if (lockdown != null && lockdown.Done) return null;
            return VossNPC.HeardTruth ? "Release the ECHO data to the public  (Ending B)" : "Use the terminal";
        }

        public void Interact(GameObject player)
        {
            var hud = FindAnyObjectByType<GameHUD>();
            if (hud != null && (hud.NoteOpen || hud.NoteClosedThisFrame)) return;
            if (lockdown != null && lockdown.Done) return;
            if (!VossNPC.HeardTruth)
            {
                if (deniedClip) AudioSource.PlayClipAtPoint(deniedClip, transform.position, 0.8f);
                if (hud) hud.ShowMessage("ACCESS DENIED - Project ECHO files are encrypted. Find Dr. Voss.");
                return;
            }
            if (uploadClip) AudioSource.PlayClipAtPoint(uploadClip, transform.position, 1f);
            if (hud) hud.ShowMessage("Uploading PROJECT ECHO files... 100%");
            if (lockdown) lockdown.Begin(2, player.transform);
        }
    }
}
