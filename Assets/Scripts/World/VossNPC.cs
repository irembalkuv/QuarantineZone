using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace QuarantineZone
{
    /// <summary>
    /// Dr. Elena Voss. The first E starts her confession (the story twist): she turns to the player and talks,
    /// with subtitles at the bottom of the screen. Each line moves on when the voice line ends (or with E).
    /// After that she is choice A: follow orders and extract her.
    /// </summary>
    public class VossNPC : MonoBehaviour, IInteractable
    {
        public LabLockdown lockdown;
        public AudioClip talkClip;
        [TextArea(3, 10)] public string[] confession;
        public AudioClip[] voiceLines;      // one recorded line per subtitle
        public AudioSource voice;
        public static bool HeardTruth;

        Animator anim;
        bool talking;
        GameObject subtitleRoot;
        Text subtitleText;

        void Awake() { HeardTruth = false; anim = GetComponentInChildren<Animator>(); }

        public string PromptText()
        {
            if (talking || (lockdown != null && lockdown.Done)) return null;
            return HeardTruth ? "Follow orders - extract Dr. Voss  (Ending A)" : "Talk to Dr. Voss";
        }

        public void Interact(GameObject player)
        {
            var hud = FindAnyObjectByType<GameHUD>();
            if (talking || (hud != null && (hud.NoteOpen || hud.NoteClosedThisFrame))) return;
            if (lockdown != null && lockdown.Done) return;
            if (!HeardTruth) { StartCoroutine(Talk(hud, player)); return; }
            if (lockdown) lockdown.Begin(1, player.transform);
        }

        IEnumerator Talk(GameHUD hud, GameObject player)
        {
            talking = true;
            var pc = player.GetComponent<PlayerController>();
            if (pc) pc.InputLocked = true;
            if (anim) anim.SetBool("Talking", true);
            Vector3 flat = player.transform.position - transform.position; flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
            BuildSubtitles(hud);
            subtitleRoot.SetActive(true);

            for (int i = 0; i < confession.Length; i++)
            {
                subtitleText.text = "<color=#E8C25A>DR. ELENA VOSS</color>\n" + confession[i].Replace("\n\n", " ").Replace("\n", " ");
                float length = 6f;
                if (voice != null && voiceLines != null && i < voiceLines.Length && voiceLines[i] != null)
                {
                    voice.Stop(); voice.clip = voiceLines[i]; voice.Play();
                    length = voiceLines[i].length;
                }
                else if (talkClip) AudioSource.PlayClipAtPoint(talkClip, transform.position, 0.5f);

                float t = 0f;
                yield return null;
                while (t < length + 0.6f)
                {
                    t += Time.deltaTime;
                    var kb = Keyboard.current;
                    if (t > 0.3f && kb != null && (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) break;
                    yield return null;
                }
            }
            if (voice) voice.Stop();
            subtitleRoot.SetActive(false);
            if (pc) pc.InputLocked = false;
            yield return null;
            HeardTruth = true;
            talking = false;
            if (hud)
            {
                hud.SetObjective("Decide: take Dr. Voss with you, or release the ECHO data from the server room terminal");
                hud.ShowHint("Press E on Dr. Voss to extract her (Ending A) - or upload the files at the terminal in the west server room (Ending B).");
            }
        }

        void BuildSubtitles(GameHUD hud)
        {
            if (subtitleRoot != null) return;
            subtitleRoot = new GameObject("Voss Subtitles");
            var canvas = subtitleRoot.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
            var scaler = subtitleRoot.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;

            var bar = new GameObject("Bar", typeof(RectTransform)); bar.transform.SetParent(subtitleRoot.transform, false);
            var brt = bar.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0f); brt.anchorMax = new Vector2(0.5f, 0f); brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 120f); brt.sizeDelta = new Vector2(1400f, 200f);
            bar.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

            var txt = new GameObject("Text", typeof(RectTransform)); txt.transform.SetParent(bar.transform, false);
            var trt = txt.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(40f, 20f); trt.offsetMax = new Vector2(-40f, -16f);
            subtitleText = txt.AddComponent<Text>();
            subtitleText.font = hud != null && hud.objectiveText != null ? hud.objectiveText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            subtitleText.fontSize = 30; subtitleText.color = Color.white; subtitleText.alignment = TextAnchor.UpperCenter;
            subtitleText.supportRichText = true; subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap; subtitleText.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = txt.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.9f); sh.effectDistance = new Vector2(2f, -2f);

            var skip = new GameObject("Skip", typeof(RectTransform)); skip.transform.SetParent(bar.transform, false);
            var srt = skip.GetComponent<RectTransform>(); srt.anchorMin = srt.anchorMax = new Vector2(1f, 1f); srt.pivot = new Vector2(1f, 1f);
            srt.anchoredPosition = new Vector2(-16f, -10f); srt.sizeDelta = new Vector2(200f, 30f);
            var st = skip.AddComponent<Text>(); st.font = subtitleText.font; st.fontSize = 20; st.color = new Color(1f, 1f, 1f, 0.55f);
            st.alignment = TextAnchor.UpperRight; st.text = "[E] skip";
            subtitleRoot.SetActive(false);
        }
    }
}
