using UnityEngine;
using UnityEngine.UI;
using OneHandPuzzle.Prototypes.NewPuzzle;

public sealed class MenuAyame : MonoBehaviour
{
    [SerializeField] private PuzzleCatalog catalog;
    [SerializeField] private Image portrait;
    [SerializeField] private PrototypeCharacterJiggle jiggle;
    [SerializeField] private PrototypeCharacterSpeech speech;
    [SerializeField] private PrototypeTalkingMouthGraphic mouth;
    [SerializeField] private AudioSource voice;

    public void Build(PuzzleCatalog value)
    {
        catalog = value;
        int index = AyameAppearanceProgress.SelectedIndex(catalog);
        portrait.gameObject.SetActive(index >= 0);
        if (index < 0) return;
        speech.ResetSpeech();
        var appearance = catalog.AyameAppearanceAt(index);
        portrait.sprite = appearance.portrait;
        appearance.interaction.Apply(jiggle, mouth);
    }

    public void Interact()
    {
        if (!isActiveAndEnabled || ScreenTransition.IsBusy || portrait.sprite == null) return;
        jiggle.Pulse();
        speech.TrySpeak();
    }

    private void Update()
    {
        if (voice != null) voice.volume = GamePreferences.EffectsVolume;
    }

    private void OnDisable()
    {
        if (speech != null) speech.ResetSpeech();
        if (jiggle != null) jiggle.ResetJiggle();
    }
}
