using UnityEngine;
using UnityEngine.UI;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    public sealed class PrototypeCharacterSpeech : MonoBehaviour
    {
        [SerializeField] private RectTransform bubble;
        [SerializeField] private Text bubbleText;
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private PrototypeTalkingMouthGraphic talkingMouth;
        [SerializeField, Range(0.06f, 0.3f)] private float mouthFrameSeconds = 0.12f;
        [SerializeField, TextArea(2, 4)] private string[] phrases =
        {
            "¡Vamos, tú puedes!",
            "Estoy aquí para ayudarte.",
            "¡Un poquito más de tiempo!",
            "Sin prisa... ¡pero sin pausa!",
            "Lo estás haciendo muy bien."
        };
        [Tooltip("Assign Ayame's short voice clips. One is chosen at random per intervention.")]
        [SerializeField] private AudioClip[] sounds = new AudioClip[0];
        [SerializeField, Range(0, 1)] private float voiceVolume = 0.8f;
        [SerializeField, Min(0.1f)] private float appearSeconds = 0.2f;
        [SerializeField, Min(0.1f)] private float disappearSeconds = 0.18f;
        [SerializeField, Min(0.5f)] private float readingSeconds = 2.5f;
        [SerializeField, Min(0)] private float secondsPerCharacter = 0.045f;
        [SerializeField, Min(0)] private float gapSeconds = 0.6f;

        private double startedAt;
        private double hideAt;
        private double mouthAnimationEndsAt;
        private double nextSpeechAt = double.NegativeInfinity;
        private bool speaking;
        private int previousPhrase = -1;
        private int previousSound = -1;

        private void Awake() => ResetSpeech();

        public bool TrySpeak()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (!isActiveAndEnabled || bubble == null || bubbleText == null || speaking || now < nextSpeechAt)
                return false;

            int phrase = PickPhrase();
            if (phrase < 0) return false;
            previousPhrase = phrase;
            bubbleText.text = phrases[phrase];
            // Reserve enough time for both the complete sentence and the selected clip.
            double hold = Mathf.Max(readingSeconds, bubbleText.text.Length * secondsPerCharacter);
            double spokenSeconds = System.Math.Min(hold, Mathf.Max(0.8f, bubbleText.text.Length * 0.055f));
            int sound = PickSound();
            if (sound >= 0 && voiceSource != null)
            {
                previousSound = sound;
                voiceSource.PlayOneShot(sounds[sound], voiceVolume);
                hold = System.Math.Max(hold, sounds[sound].length);
                spokenSeconds = sounds[sound].length;
            }
            startedAt = now;
            hideAt = now + Mathf.Max(0.01f, appearSeconds) + hold;
            mouthAnimationEndsAt = now + spokenSeconds;
            nextSpeechAt = hideAt + Mathf.Max(0.01f, disappearSeconds) + Mathf.Max(0, gapSeconds);
            speaking = true;
            bubble.localScale = Vector3.zero;
            bubble.gameObject.SetActive(true);
            if (talkingMouth != null) talkingMouth.SetMouthOpen(true);
            return true;
        }

        private void Update()
        {
            if (!speaking) return;
            double now = Time.realtimeSinceStartupAsDouble;
            int syllable = (int)((now - startedAt) / Mathf.Max(0.01f, mouthFrameSeconds));
            if (talkingMouth != null)
                talkingMouth.SetMouthOpen(now < mouthAnimationEndsAt && now < hideAt && syllable % 6 != 1 && syllable % 6 != 4);
            float scale;
            if (now < hideAt)
                scale = Mathf.SmoothStep(0, 1, (float)(now - startedAt) / Mathf.Max(0.01f, appearSeconds));
            else
            {
                float progress = (float)(now - hideAt) / Mathf.Max(0.01f, disappearSeconds);
                if (progress >= 1)
                {
                    speaking = false;
                    bubble.localScale = Vector3.zero;
                    bubble.gameObject.SetActive(false);
                    return;
                }
                scale = Mathf.SmoothStep(1, 0, progress);
            }
            bubble.localScale = Vector3.one * scale;
        }

        public void ResetSpeech()
        {
            speaking = false;
            nextSpeechAt = double.NegativeInfinity;
            if (talkingMouth != null) talkingMouth.SetMouthOpen(false);
            if (voiceSource != null) voiceSource.Stop();
            if (bubble == null) return;
            bubble.localScale = Vector3.zero;
            bubble.gameObject.SetActive(false);
        }

        private void OnDisable() => ResetSpeech();

        // Skip empty entries and avoid consecutive repeats when alternatives exist.
        private int PickPhrase()
        {
            if (phrases == null) return -1;
            int count = 0;
            for (int i = 0; i < phrases.Length; i++)
                if (!string.IsNullOrWhiteSpace(phrases[i]) && i != previousPhrase) count++;
            if (count == 0)
                return previousPhrase >= 0 && previousPhrase < phrases.Length &&
                    !string.IsNullOrWhiteSpace(phrases[previousPhrase]) ? previousPhrase : -1;
            int pick = Random.Range(0, count);
            for (int i = 0; i < phrases.Length; i++)
                if (!string.IsNullOrWhiteSpace(phrases[i]) && i != previousPhrase && pick-- == 0) return i;
            return -1;
        }

        private int PickSound()
        {
            if (sounds == null) return -1;
            int count = 0;
            for (int i = 0; i < sounds.Length; i++)
                if (sounds[i] != null && i != previousSound) count++;
            if (count == 0)
                return previousSound >= 0 && previousSound < sounds.Length && sounds[previousSound] != null
                    ? previousSound : -1;
            int pick = Random.Range(0, count);
            for (int i = 0; i < sounds.Length; i++)
                if (sounds[i] != null && i != previousSound && pick-- == 0) return i;
            return -1;
        }
    }
}
