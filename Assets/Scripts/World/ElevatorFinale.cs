using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace QuarantineZone
{
    /// <summary>
    /// The service elevator at the end of the laboratory. Dr. Voss waits inside.
    /// Ending A (orders followed): as the player steps in, Voss is shot from behind, the radio confirms the kill.
    /// Ending B (data released): the two of them ride up together.
    /// Then the screen fades out and the Ending scene loads.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ElevatorFinale : MonoBehaviour
    {
        public Animator voss;
        public Transform shooter;
        public Light muzzleFlash;
        public GameObject bloodPool;
        public AudioClip shotClip, radioClip, doorClip;
        public string endingScene = "Ending";
        bool done;

        void OnTriggerEnter(Collider other)
        {
            var pc = other.GetComponent<PlayerController>();
            if (done || pc == null) return;
            done = true;
            StartCoroutine(Run(pc));
        }

        IEnumerator Run(PlayerController pc)
        {
            pc.InputLocked = true;
            var hud = FindAnyObjectByType<GameHUD>();
            if (voss)
            {
                Vector3 d = voss.transform.position - pc.transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) pc.transform.rotation = Quaternion.LookRotation(d);
            }

            if (EndingState.Choice == 1)
            {
                if (shooter) shooter.gameObject.SetActive(true);
                yield return new WaitForSeconds(0.9f);
                Vector3 from = shooter ? shooter.position + Vector3.up * 1.4f : pc.transform.position - pc.transform.forward * 6f;
                if (shotClip) AudioSource.PlayClipAtPoint(shotClip, from, 1f);
                if (muzzleFlash) { muzzleFlash.enabled = true; }
                if (voss) voss.SetBool("Dead", true);
                yield return new WaitForSeconds(0.07f);
                if (muzzleFlash) muzzleFlash.enabled = false;
                yield return new WaitForSeconds(0.25f);
                if (shotClip) AudioSource.PlayClipAtPoint(shotClip, from, 0.9f);
                if (muzzleFlash) { muzzleFlash.enabled = true; yield return new WaitForSeconds(0.07f); muzzleFlash.enabled = false; }
                yield return new WaitForSeconds(0.5f);
                if (bloodPool) bloodPool.SetActive(true);
                yield return new WaitForSeconds(1.2f);
                float wait = 2f;
                if (radioClip)
                {
                    var src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.volume = 1f; src.clip = radioClip; src.Play();
                    wait = radioClip.length + 0.5f;
                }
                yield return new WaitForSeconds(wait);
            }
            else
            {
                if (doorClip) AudioSource.PlayClipAtPoint(doorClip, transform.position, 1f);
                yield return new WaitForSeconds(1.8f);
            }
            yield return Fade(1.6f);
            SceneFlow.Load(endingScene);
        }

        IEnumerator Fade(float time)
        {
            var go = new GameObject("Fade");
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 100;
            var img = new GameObject("Black", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            var rt = img.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                img.color = new Color(0f, 0f, 0f, t / time);
                AudioListener.volume = Mathf.Lerp(GameState.MasterVolume, 0f, t / time);
                yield return null;
            }
            img.color = Color.black;
            AudioListener.volume = GameState.MasterVolume;
        }
    }
}
