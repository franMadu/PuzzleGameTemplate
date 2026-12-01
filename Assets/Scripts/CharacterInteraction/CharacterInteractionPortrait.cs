using UnityEngine;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    // Bind a reusable portrait to its authored outfit settings, with independent spring state.
    public sealed class CharacterInteractionPortrait : MonoBehaviour
    {
        [SerializeField] private CharacterInteractionProfile profile;
        [SerializeField] private PrototypeCharacterJiggle jiggle;
        [SerializeField] private PrototypeTalkingMouthGraphic mouth;

        private void OnEnable()
        {
            if (profile != null && jiggle != null && mouth != null) profile.Apply(jiggle, mouth);
        }

        public void Interact()
        {
            if (jiggle != null) jiggle.Pulse();
        }
    }
}
