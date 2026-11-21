using UnityEngine;
using UnityEngine.UI;

namespace QuarantineZone
{
    /// <summary>Which ending the player chose in the laboratory (1 = A, 2 = B).</summary>
    public static class EndingState
    {
        public static int Choice = 1;
    }

    /// <summary>Ending scene: shows Ending A or Ending B depending on the final choice.</summary>
    public class EndingScreen : MonoBehaviour
    {
        public Image background;
        public Sprite imageA, imageB;
        public Text title, body;
        [TextArea(3, 10)] public string titleA, textA, titleB, textB;
        public AudioClip voiceA, voiceB;     // the soldier's closing words

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            bool b = EndingState.Choice == 2;
            if (background) background.sprite = b ? imageB : imageA;
            if (title) title.text = (background != null && background.sprite != null) ? "" : (b ? titleB : titleA); // the ending images already carry their title
            if (body) body.text = b ? textB : textA;
            if (body && background != null && background.sprite != null) body.rectTransform.anchoredPosition += new Vector2(0f, -80f); // leave room for the title painted on the image
            var clip = b ? voiceB : voiceA;
            if (clip != null) StartCoroutine(Speak(clip));
        }

        System.Collections.IEnumerator Speak(AudioClip clip)
        {
            yield return new WaitForSeconds(1.2f);
            var src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.volume = 1f; src.clip = clip; src.Play();
        }
    }
}
