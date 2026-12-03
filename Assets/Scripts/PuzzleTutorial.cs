using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class PuzzleTutorial : MonoBehaviour
{
    private const int Size = 3;
    // Positions of the hole when unwinding the solved board, starting at bottom right.
    private static readonly int[] Scramble = { 5, 4, 7, 6, 3, 0, 1, 2, 5 };
    private static readonly PuzzleShuffle.Deal InitialDeal = CreateDeal();
    private static readonly string[] PhaseTitles =
        { "Primer movimiento", "Fila superior", "Columna izquierda", "Bloque final" };
    private static readonly int[] PhaseEndMoves = { 1, 4, 7, 9 };
    private Puzzle puzzle;
    private DialogueController dialogue;
    private StoryStep step;
    private RectTransform layout;
    private Action finished;
    private int stopAfterMove;
    private int phase = -1;
    private Text title;
    private PuzzleTutorialGuideGraphic guide;

    public static bool Validate(StoryStep step)
    {
        if (step.tutorialImage == null || step.conversation == null) return false;
        int moves = 0, phases = 0;
        foreach (var line in step.conversation.Lines)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.text) || line.guidedMoves == 0) continue;
            moves += line.guidedMoves;
            if (phases >= PhaseEndMoves.Length || moves != PhaseEndMoves[phases++]) return false;
        }
        return moves == InitialDeal.MinimumMoves && phases == PhaseTitles.Length;
    }

    public void Begin(Puzzle board, DialogueController controller, StoryStep storyStep, RectTransform puzzleLayout,
        Text gameTitle, Action onFinished)
    {
        puzzle = board;
        dialogue = controller;
        step = storyStep;
        layout = puzzleLayout;
        title = gameTitle;
        finished = onFinished;
        puzzle.Configure(step.tutorialImage, Size, InitialDeal);
        guide = new GameObject("Tutorial Guide", typeof(RectTransform), typeof(PuzzleTutorialGuideGraphic))
            .GetComponent<PuzzleTutorialGuideGraphic>();
        guide.raycastTarget = false;
        guide.rectTransform.SetParent(puzzle.Board, false);
        guide.rectTransform.anchorMin = Vector2.zero;
        guide.rectTransform.anchorMax = Vector2.one;
        guide.rectTransform.offsetMin = guide.rectTransform.offsetMax = Vector2.zero;
        puzzle.SetInputBlocked(true);
        puzzle.MoveCommitted += OnMoveCommitted;
    }

    private void Start() => dialogue.PlayAlongsidePuzzle(step.conversation, layout, GuideMoves, finished);

    private void OnDestroy()
    {
        if (puzzle != null) puzzle.MoveCommitted -= OnMoveCommitted;
    }

    private void GuideMoves(int count)
    {
        stopAfterMove = puzzle.Moves + count;
        title.text = PhaseTitles[++phase];
        ShowNextMove();
        puzzle.SetInputBlocked(false);
    }

    private void OnMoveCommitted()
    {
        if (puzzle.Moves < stopAfterMove)
        {
            ShowNextMove();
            return;
        }
        puzzle.SetGuidedCell(null);
        bool solved = puzzle.Moves == InitialDeal.MinimumMoves;
        guide.FinishPhase(solved);
        if (solved) title.text = step.title;
        puzzle.SetInputBlocked(true);
        dialogue.ResumeAfterPuzzleMoves();
    }

    private void ShowNextMove()
    {
        int cell = InitialDeal.Solution[puzzle.Moves];
        puzzle.SetGuidedCell(cell);
        guide.ShowMove(phase, cell, puzzle.EmptyCell);
    }

    private static PuzzleShuffle.Deal CreateDeal()
    {
        int last = Size * Size - 1;
        var tiles = new int[last + 1];
        for (int i = 0; i < last; i++) tiles[i] = i;
        int hole = last;
        var reverseMoves = new List<int>(Scramble.Length);
        foreach (int cell in Scramble)
        {
            reverseMoves.Add(hole);
            tiles[hole] = tiles[cell];
            hole = cell;
        }
        tiles[hole] = -1;
        return new PuzzleShuffle.Deal(tiles, reverseMoves);
    }
}
