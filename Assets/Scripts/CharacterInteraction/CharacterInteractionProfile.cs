using UnityEngine;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    [CreateAssetMenu(menuName = "One Hand Puzzle/Character Interaction Profile")]
    public sealed class CharacterInteractionProfile : ScriptableObject
    {
        public Vector2 faceCenter = new Vector2(0.55f, 0.735f);
        public Vector2 faceRadius = new Vector2(0.155f, 0.09f);
        public PrototypeCharacterJiggle.Region[] regions;
        public Texture2D openMouthTexture;
        public Rect sourcePixels = new Rect(585, 824, 100, 100);
        public Rect targetRegion = new Rect(383f / 781, 819f / 1254, 100f / 781, 100f / 1254);
        public Vector2 maskCenter = new Vector2(0.47f, 0.55f);
        public Vector2 maskRadius = new Vector2(0.38f, 0.35f);
        [Range(0.05f, 0.5f)] public float maskFeather = 0.2f;

        public void Apply(PrototypeCharacterJiggle jiggle, PrototypeTalkingMouthGraphic mouth)
        {
            ApplyMotion(jiggle);
            mouth.Configure(openMouthTexture, sourcePixels, targetRegion, maskCenter, maskRadius, maskFeather);
        }

        public void ApplyMotion(PrototypeCharacterJiggle jiggle) => jiggle.Configure(regions, faceCenter, faceRadius);
    }
}
