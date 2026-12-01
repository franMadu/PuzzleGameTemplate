#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    public static class PrototypeSpeechValidation
    {
        [MenuItem("Tools/One Hand Puzzle/Prototypes/Validate Ayame Speech")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Prototypes/NewPuzzle/NewPuzzlePrototype.unity");
            AudioClip shortClip = null, longClip = null;
            try
            {
                var controller = scene.GetRootGameObjects().SelectMany(root =>
                    root.GetComponentsInChildren<NewPuzzlePrototype>(true)).Single();
                controller.ValidateBindings();
                ValidateJiggle(controller);
                var speech = controller.GetComponent<PrototypeCharacterSpeech>();
                var bubble = Get<RectTransform>(speech, "bubble");
                var text = Get<Text>(speech, "bubbleText");
                var mouth = Get<PrototypeTalkingMouthGraphic>(speech, "talkingMouth");
                Require(mouth != null && !mouth.IsMouthOpen && !mouth.raycastTarget, "Mouth is closed initially and never blocks input");
                Require(Get<Image>(mouth, "portrait") != null && Get<PrototypeCharacterJiggle>(mouth, "deformation") != null &&
                    Get<Texture2D>(mouth, "openMouthTexture") != null, "Authored mouth texture and portrait bindings exist");
                Require(Get<Rect>(mouth, "sourcePixels").width == 100 && Get<Rect>(mouth, "targetRegion").width > 0.12f,
                    "Mouth source and target rectangles are serialized correctly");
                var portraitSprite = mouth.GetComponentInParent<Image>().sprite;
                Require(bubble != null && text != null && Get<AudioSource>(speech, "voiceSource") != null, "Scene bindings");
                Require(!bubble.gameObject.activeSelf && bubble.localScale == Vector3.zero, "Hidden before first click");
                Require(!bubble.GetComponent<PrototypeSpeechBubbleGraphic>().raycastTarget && !text.raycastTarget,
                    "Speech never intercepts puzzle input");
                Require(Get<string[]>(speech, "phrases").All(phrase => !phrase.Contains("\u00c3") && !phrase.Contains("\u00c2")),
                    "Spanish phrases are valid Unicode");

                controller.NewBoard();
                controller.ChargeTime();
                Require(!bubble.gameObject.activeSelf, "No speech before starting");
                controller.StartRound();
                controller.ChargeTime();
                Require(bubble.gameObject.activeSelf && !string.IsNullOrEmpty(text.text), "First valid click shows sentence");
                Require(mouth.IsMouthOpen, "Speech opens the mouth immediately");
                string first = text.text;
                double deadline = Get<double>(speech, "nextSpeechAt");
                controller.ChargeTime();
                Require(text.text == first && Get<double>(speech, "nextSpeechAt") == deadline,
                    "Rapid clicks cannot replace text or restart animation");
                Require(Get<TimedPuzzleRound>(controller, "round").TimeCharge.ChargePresses == 2,
                    "Rapid clicks still charge time");

                double now = Time.realtimeSinceStartupAsDouble;
                Set(speech, "startedAt", now - 0.15);
                Invoke(speech, "Update");
                Require(!mouth.IsMouthOpen, "Talking alternates to a closed mouth");
                Set(speech, "startedAt", now - 0.27);
                Invoke(speech, "Update");
                Require(mouth.IsMouthOpen, "Talking alternates back to an open mouth");
                Require(mouth.GetComponentInParent<Image>().sprite == portraitSprite, "Talking never swaps the body pose");
                Set(speech, "startedAt", now - Get<float>(speech, "appearSeconds") * 0.5);
                Invoke(speech, "Update");
                Require(bubble.localScale.x > 0 && bubble.localScale.x < 1, "Bubble grows on entry");
                Set(speech, "startedAt", now - 1);
                Invoke(speech, "Update");
                Require(bubble.localScale == Vector3.one, "Bubble holds at full size");
                Set(speech, "hideAt", now - Get<float>(speech, "disappearSeconds") * 0.5);
                Invoke(speech, "Update");
                Require(bubble.localScale.x > 0 && bubble.localScale.x < 1, "Bubble shrinks on exit");
                Set(speech, "hideAt", now - 1);
                Invoke(speech, "Update");
                Require(!bubble.gameObject.activeSelf && bubble.localScale == Vector3.zero, "Bubble disappears completely");
                Require(!mouth.IsMouthOpen, "End of speech closes the mouth");
                Require(!speech.TrySpeak(), "Gap rejects another intervention");
                Set(speech, "nextSpeechAt", double.NegativeInfinity);
                Require(speech.TrySpeak() && text.text != first, "Next phrase does not immediately repeat");
                controller.RetryRound();
                Require(!bubble.gameObject.activeSelf, "Retry cancels speech");
                Require(!mouth.IsMouthOpen, "Retry closes the mouth");

                shortClip = AudioClip.Create("Short test voice", 4410, 1, 44100, false);
                longClip = AudioClip.Create("Long test voice", 220500, 1, 44100, false);
                Set(speech, "sounds", new[] { null, shortClip, longClip });
                for (int i = 0; i < 4; i++)
                {
                    speech.ResetSpeech();
                    int previous = Get<int>(speech, "previousSound");
                    Require(speech.TrySpeak(), "Configured sound can trigger speech");
                    int selected = Get<int>(speech, "previousSound");
                    Require(selected >= 1 && selected != previous, "Random sound skips null entries and immediate repeats");
                    if (selected == 2)
                        Require(Get<double>(speech, "hideAt") - Get<double>(speech, "startedAt") >= 5,
                            "Long voice extends reading interval");
                }
                speech.ResetSpeech();
                Set(speech, "phrases", new[] { null, " ", "Una sola frase." });
                Require(speech.TrySpeak() && text.text == "Una sola frase.", "Empty phrases skipped");
                speech.ResetSpeech();
                Require(speech.TrySpeak(), "Single valid phrase can repeat");
                speech.ResetSpeech();
                Set(speech, "phrases", Array.Empty<string>());
                Require(!speech.TrySpeak(), "Missing phrases handled");
                speech.enabled = false;
                Require(!bubble.gameObject.activeSelf, "Disabling speech hides bubble");
                TimedPuzzleValidation.Run();
                Debug.Log("AYAME_SPEECH_VALIDATION_PASS: authored scene, jiggle impulses/settling/stable hitbox, entry/hold/exit, cooldown, charging, random phrases/sounds, long clips, reset and 392-board regression.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                if (shortClip != null) UnityEngine.Object.DestroyImmediate(shortClip);
                if (longClip != null) UnityEngine.Object.DestroyImmediate(longClip);
            }
        }

        private static void ValidateJiggle(NewPuzzlePrototype controller)
        {
            var jiggle = Get<PrototypeCharacterJiggle>(controller, "characterJiggle");
            var portrait = jiggle.GetComponent<RectTransform>();
            Set(jiggle, "idleSway", false);
            Vector2 position = portrait.anchoredPosition;
            Vector3 scale = portrait.localScale;
            jiggle.ResetJiggle();
            controller.NewBoard();
            controller.StartRound();
            controller.ChargeTime();
            var regions = Get<PrototypeCharacterJiggle.Region[]>(jiggle, "regions");
            Require(regions.Length == 11 && regions.All(region => region.velocity > 0), "Click triggers all eleven local springs");
            float first = regions[0].velocity;
            controller.ChargeTime();
            Require(regions[0].velocity > first, "Rapid clicks add spring impulses during speech");
            var simulate = typeof(PrototypeCharacterJiggle).GetMethod("Simulate", BindingFlags.Instance | BindingFlags.NonPublic);
            simulate.Invoke(jiggle, new object[] { 0.04f });
            Require(regions.All(region => region.displacement > 0), "Local springs move after click");
            Require(regions.Select(region => region.displacement).Distinct().Count() > 1, "Regions have independent responses");
            using (var mesh = new VertexHelper())
            {
                var quad = new UIVertex[4];
                Vector3[] points = { new Vector3(-100, -200), new Vector3(-100, 200), new Vector3(100, 200), new Vector3(100, -200) };
                Vector2[] uv = { new Vector2(0.2f, 0.1f), new Vector2(0.2f, 0.9f), new Vector2(0.8f, 0.9f), new Vector2(0.8f, 0.1f) };
                for (int i = 0; i < 4; i++) { quad[i] = UIVertex.simpleVert; quad[i].position = points[i]; quad[i].uv0 = uv[i]; }
                mesh.AddUIVertexQuad(quad);
                jiggle.ModifyMesh(mesh);
                UIVertex moved = default;
                int columns = Get<int>(jiggle, "meshColumns"), rows = Get<int>(jiggle, "meshRows");
                Require(mesh.currentVertCount == (columns + 1) * (rows + 1), "Sprite is subdivided for local deformation");
                int x = Mathf.RoundToInt(regions[3].center.x * columns), y = Mathf.RoundToInt(regions[3].center.y * rows);
                mesh.PopulateUIVertex(ref moved, y * (columns + 1) + x);
                Vector3 original = points[0] + new Vector3((float)x / columns * 200, (float)y / rows * 400);
                Require(Vector3.Distance(moved.position, original) > 0.1f, "Chest vertices move locally");
                mesh.PopulateUIVertex(ref moved, 0);
                Require(moved.position == points[0], "Sprite border stays fixed");
                for (int i = 0; i < mesh.currentVertCount; i++)
                {
                    mesh.PopulateUIVertex(ref moved, i);
                    Require(moved.uv0.x >= 0.19999f && moved.uv0.x <= 0.80001f &&
                        moved.uv0.y >= 0.09999f && moved.uv0.y <= 0.90001f, "Cropped sprite UVs are preserved");
                }
                var triangles = new System.Collections.Generic.List<UIVertex>();
                mesh.GetUIVertexStream(triangles);
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    Vector3 a = triangles[i + 1].position - triangles[i].position;
                    Vector3 b = triangles[i + 2].position - triangles[i].position;
                    Require(a.x * b.y - a.y * b.x < 0, "Deformation does not invert triangles");
                }
                Require(portrait.anchoredPosition == position && portrait.localScale == scale, "Button hitbox stays fixed");
            }
            for (int i = 0; i < 300; i++)
            {
                jiggle.Pulse();
                simulate.Invoke(jiggle, new object[] { 0.01f });
                Require(regions.All(region => Mathf.Abs(region.displacement) <= region.maxDisplacement), "Rapid clicks stay bounded");
            }
            simulate.Invoke(jiggle, new object[] { 8f });
            Require(regions.All(region => region.displacement == 0 && region.velocity == 0), "Springs settle exactly");
            var offset = typeof(PrototypeCharacterJiggle).GetMethod("OffsetFor", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var region in regions)
            {
                jiggle.ResetJiggle();
                region.Pulse();
                simulate.Invoke(jiggle, new object[] { 0.04f });
                Require(((Vector2)offset.Invoke(jiggle, new object[] { region.center })).magnitude > 0,
                    "Each region moves on its own");
                Require((Vector2)offset.Invoke(jiggle, new object[] { Get<Vector2>(jiggle, "faceCenter") }) == Vector2.zero,
                    "Face remains protected");
                Require((Vector2)offset.Invoke(jiggle, new object[] { new Vector2(0.2f, 0.45f) }) == Vector2.zero,
                    "Unselected body areas remain still");
            }
            jiggle.Pulse();
            controller.RetryRound();
            Require(regions.All(region => region.displacement == 0 && region.velocity == 0), "Retry resets all local springs");
            ValidateIdleSway(jiggle, portrait, position, scale);
        }

        private static void ValidateIdleSway(PrototypeCharacterJiggle jiggle, RectTransform portrait, Vector2 position, Vector3 scale)
        {
            Set(jiggle, "idleSway", true);
            Set(jiggle, "swayPhase", 0f);
            var simulate = typeof(PrototypeCharacterJiggle).GetMethod("Simulate", BindingFlags.Instance | BindingFlags.NonPublic);
            var idleOffset = typeof(PrototypeCharacterJiggle).GetMethod("IdleOffsetFor", BindingFlags.Instance | BindingFlags.NonPublic);
            Vector2 size = new Vector2(470, 754);
            Vector2 Offset(Vector2 point) => (Vector2)idleOffset.Invoke(jiggle, new object[] { point, size });
            float period = Get<float>(jiggle, "swayPeriod");
            simulate.Invoke(jiggle, new object[] { period * 0.25f });
            Vector2 hips = Offset(new Vector2(0.56f, 0.25f));
            Vector2 shoulders = Offset(new Vector2(0.55f, 0.65f));
            Require(hips.x > 0 && shoulders.x < 0, "Idle hips and shoulders sway in opposite directions");
            Require(Offset(new Vector2(0.5f, 0)) == Vector2.zero, "Cropped lower border stays anchored during sway");
            Vector2 faceA = new Vector2(0.5f, 0.74f), faceB = new Vector2(0.6f, 0.76f);
            float originalDistance = Vector2.Distance(Vector2.Scale(faceA, size), Vector2.Scale(faceB, size));
            float movedDistance = Vector2.Distance(Vector2.Scale(faceA, size) + Offset(faceA), Vector2.Scale(faceB, size) + Offset(faceB));
            Require(Mathf.Abs(originalDistance - movedDistance) < 0.001f, "Idle animation moves the face rigidly without warping it");
            float phase = Get<float>(jiggle, "swayPhase");
            jiggle.ResetJiggle();
            Require(Get<float>(jiggle, "swayPhase") == phase, "Retry and non-running state preserve idle continuity");
            simulate.Invoke(jiggle, new object[] { period * 0.5f });
            Require(Offset(new Vector2(0.56f, 0.25f)).x < 0, "Idle sway alternates sides");
            jiggle.Pulse();
            simulate.Invoke(jiggle, new object[] { 0.02f });
            Require(Get<PrototypeCharacterJiggle.Region[]>(jiggle, "regions").Any(region => region.displacement != 0),
                "Click springs play together with idle sway");
            Require(portrait.anchoredPosition == position && portrait.localScale == scale, "Idle animation never moves the button hitbox");
            jiggle.ResetJiggle();
        }

        private static FieldInfo Field(object target, string name) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        private static T Get<T>(object target, string name) => (T)Field(target, name).GetValue(target);
        private static void Set(object target, string name, object value) => Field(target, name).SetValue(target, value);
        private static void Invoke(object target, string name) => target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Ayame speech: " + message);
        }
    }
}
#endif
