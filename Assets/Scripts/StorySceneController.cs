using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static PuzzleUI;

public class StorySceneController : MonoBehaviour
{
    [SerializeField] private PuzzleCatalog catalog;
    [SerializeField] private DialogueController dialogue;
    [SerializeField] private RectTransform endingScreen;
    [SerializeField] private RectTransform errorScreen;

    private IEnumerator Start()
    {
        GameAudio.PlayMusic(null);
        if (catalog == null || catalog.Story == null)
        {
            ShowError("Asigna un catálogo y una secuencia de historia.");
            yield break;
        }
        if (!catalog.Story.Validate(catalog, out string error))
        {
            ShowError(error);
            yield break;
        }
        if (PuzzleSession.IsReplay)
        {
            yield return Replay();
            yield break;
        }
        // Each puzzle uses the difficulty authored in the catalog, also when resuming.
        PuzzleSession.StoryMode = true;
        while (!StoryProgress.Completed(catalog))
        {
            while (!ScreenTransition.AcceptsSceneChanges) yield return null;
            int index = StoryProgress.CurrentIndex(catalog);
            var step = catalog.Story[index];
            var moment = catalog.Story.MomentAt(index);
            if (step.kind == StoryStepKind.Tutorial)
            {
                ScreenTransition.LoadStoryScene(PuzzleSession.GameScenes[0], moment, dialogue.StageBackground);
                yield break;
            }
            if (step.kind == StoryStepKind.Puzzle)
            {
                PuzzleSession.Chapter = step.puzzleIndex;
                PuzzleSession.Difficulty = catalog[step.puzzleIndex].StoryDifficulty;
                ScreenTransition.LoadStoryScene(PuzzleSession.GameScenes[PuzzleSession.Difficulty], moment, dialogue.StageBackground);
                yield break;
            }
            yield return PlayScene(index, catalog.Story.Count - 1);
            StoryProgress.Advance(catalog, step.id);
            yield return null;
        }
        endingScreen.gameObject.SetActive(true);
        endingScreen.SetAsLastSibling();
        var content = endingScreen.Find("Content");
        MenuControls.Get<Text>(content, "Ending").text = catalog.EndingText;
        MenuControls.Bind(content, "Back", ReturnToMenu);
    }

    private IEnumerator Replay()
    {
        while (PuzzleSession.ReplayIndex <= PuzzleSession.ReplayEnd && PuzzleSession.ReplayIndex < catalog.Story.Count)
        {
            while (!ScreenTransition.AcceptsSceneChanges) yield return null;
            int index = PuzzleSession.ReplayIndex;
            var step = catalog.Story[index];
            var moment = catalog.Story.MomentAt(index);
            if (step.kind == StoryStepKind.Tutorial)
            {
                ScreenTransition.LoadStoryScene(PuzzleSession.GameScenes[0], moment, dialogue.StageBackground);
                yield break;
            }
            if (step.kind == StoryStepKind.Puzzle)
            {
                PuzzleSession.Chapter = step.puzzleIndex;
                ScreenTransition.LoadStoryScene(PuzzleSession.GameScenes[PuzzleSession.Difficulty], moment, dialogue.StageBackground);
                yield break;
            }
            yield return PlayScene(index, Mathf.Min(PuzzleSession.ReplayEnd, catalog.Story.Count - 1));
            PuzzleSession.ReplayIndex++;
            yield return null;
        }
        PuzzleSession.EndReplay();
        PuzzleSession.MenuPage = PuzzleMenuPage.Library;
        ScreenTransition.LoadScene(PuzzleSession.MenuScene);
    }

    private IEnumerator PlayScene(int index, int lastIndex)
    {
        var story = catalog.Story;
        var moment = story.MomentAt(index);
        bool hasNext = index < lastIndex;
        bool keepStage = hasNext && StorySequence.SameMoment(moment, story.MomentAt(index + 1));
        bool fadeOnFinish = hasNext && !keepStage;
        bool finished = false;
        void Begin()
        {
            ScreenTransition.QueueSceneClock(moment);
            var step = story[index];
            dialogue.PlayStoryConversation(step.conversation, () => finished = true, keepStage, fadeOnFinish,
                !step.requiredIntro);
        }
        if (ScreenTransition.HasNewStoryMoment(moment)) ScreenTransition.Change(Begin);
        else Begin();
        while (!finished) yield return null;
    }

    private void ShowError(string error)
    {
        Debug.LogError(error, this);
        errorScreen.gameObject.SetActive(true);
        errorScreen.SetAsLastSibling();
        var content = errorScreen.Find("Content");
        MenuControls.Get<Text>(content, "Error").text = error;
        MenuControls.Bind(content, "Back", ReturnToMenu);
    }

    private void ReturnToMenu()
    {
        PuzzleSession.StoryMode = false;
        PuzzleSession.MenuPage = PuzzleMenuPage.Main;
        ScreenTransition.LoadScene(PuzzleSession.MenuScene);
    }
}
