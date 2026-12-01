using System;
using System.Reflection;
using OneHandPuzzle.Prototypes.NewPuzzle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AyameOutfitPhysicsValidation
{
    [MenuItem("Tools/One Hand Puzzle/Validate Dress and Towel Physics")]
    public static void Run()
    {
        foreach (string name in new[] { "Ayame-Maid", "Ayame-Towel" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Ayame/" + name + ".prefab");
            Require(prefab != null, "Missing outfit prefab");
            var first = Object.Instantiate(prefab);
            var second = Object.Instantiate(prefab);
            try
            {
                var binding = first.GetComponent<CharacterInteractionPortrait>();
                var profile = Get<CharacterInteractionProfile>(binding, "profile");
                var jiggle = first.GetComponent<PrototypeCharacterJiggle>();
                var other = second.GetComponent<PrototypeCharacterJiggle>();
                var image = first.GetComponent<Image>();
                Require(image.sprite != null && image.preserveAspect && !image.useSpriteMesh, "Sprite and deformation-compatible image");
                if (name == "Ayame-Maid")
                {
                    Require(AssetDatabase.GetAssetPath(image.sprite) == AyameMaidSpriteUpgrade.ImagePath, "Maid uses the production character sprite");
                    Require(Get<bool>(jiggle, "idleSway"), "Isolated maid sprite has ambient movement");
                    var actor = AssetDatabase.LoadAssetAtPath<DialogueCharacter>("Assets/Data/Characters/Ayame.asset");
                    Require(actor.TryGetAppearance("maid", out var appearance) && appearance.Portrait == image.sprite, "Dialogue outfit uses the same maid sprite");
                }
                Require(profile.regions.Length == 11, "All body, hair and clothing regions configured");
                string before = JsonUtility.ToJson(profile);
                var regions = Get<PrototypeCharacterJiggle.Region[]>(jiggle, "regions");
                Require(!ReferenceEquals(regions, profile.regions) && !ReferenceEquals(regions, Get<PrototypeCharacterJiggle.Region[]>(other, "regions")), "Independent spring state");
                Require(first.GetComponent<Button>().onClick.GetPersistentTarget(0) == binding
                    && first.GetComponent<Button>().onClick.GetPersistentMethodName(0) == nameof(CharacterInteractionPortrait.Interact), "Prefab click uses its own binding");
                // Disable ambient movement to isolate the impulse and face protection.
                typeof(PrototypeCharacterJiggle).GetField("idleSway", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(jiggle, false);
                binding.Interact();
                typeof(PrototypeCharacterJiggle).GetMethod("Simulate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(jiggle, new object[] { .05f });
                foreach (var region in regions)
                {
                    Require(region.radius.x > 0 && region.radius.y > 0 && region.center.x > 0 && region.center.x < 1 && region.center.y > 0 && region.center.y < 1, "Region lies on the portrait");
                    Require(Vector2.Distance(jiggle.DeformPoint(region.center, Vector2.one), region.center) > .000001f, "Every calibrated region reacts to a click: " + region.name);
                }
                Require(Vector2.Distance(jiggle.DeformPoint(profile.faceCenter, Vector2.one), profile.faceCenter) < .000001f, "Face remains protected");
                Require(JsonUtility.ToJson(profile) == before, "Interaction preserves shared settings");
                Require(Vector2.Distance(other.DeformPoint(profile.faceCenter, Vector2.one), profile.faceCenter) < .000001f, "Click does not affect another instance");
                for (int i = 0; i < 600; i++) typeof(PrototypeCharacterJiggle).GetMethod("Simulate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(jiggle, new object[] { 1f/60 });
                foreach (var region in regions) Require(Vector2.Distance(jiggle.DeformPoint(region.center, Vector2.one), region.center) < .00001f, "Springs settle at rest");
                var mouth = first.GetComponentInChildren<PrototypeTalkingMouthGraphic>(true);
                mouth.SetMouthOpen(true); Require(mouth.IsMouthOpen, "Mouth can be animated");
                profile.Apply(jiggle, mouth); Require(!mouth.IsMouthOpen, "Applying outfit resets the mouth");
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }
        Debug.Log("AYAME_OUTFIT_PHYSICS_VALIDATION_PASS: two prefabs, 22 calibrated regions, click bindings, isolated springs, face protection, damping and mouth reset.");
    }
    private static T Get<T>(object value, string field) => (T)value.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
    private static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
}
