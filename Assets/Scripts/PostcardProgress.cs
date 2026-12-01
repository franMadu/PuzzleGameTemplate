public static class PostcardProgress
{
    public static PostcardMark Puzzle(PuzzleCatalog catalog, int puzzle, int difficulty)
    {
        if ((PuzzleProgress.CompletedMask(puzzle, catalog.ProgressId) & (1 << difficulty)) == 0) return PostcardMark.None;
        return PuzzleProgress.BestStars(puzzle, difficulty, catalog.ProgressId) == 3 ? PostcardMark.Perfect : PostcardMark.Completed;
    }
    public static PostcardMark PuzzleAny(PuzzleCatalog catalog, int puzzle)
    {
        var mark = PostcardMark.None;
        for (int difficulty = 0; difficulty < 3; difficulty++)
        {
            var candidate = Puzzle(catalog, puzzle, difficulty);
            if ((int)candidate > (int)mark) mark = candidate;
        }
        return mark;
    }
    public static PostcardMark Section(PuzzleCatalog catalog, StorySubchapter section)
    {
        int last = catalog.Story.IndexOf(section.lastStepId);
        if (last < 0 || StoryProgress.FurthestIndex(catalog) <= last) return PostcardMark.None;
        int puzzle = catalog.Story.PuzzleIn(section);
        return puzzle >= 0 && Puzzle(catalog, puzzle, catalog[puzzle].StoryDifficulty) == PostcardMark.Perfect
            ? PostcardMark.Perfect : PostcardMark.Completed;
    }
    public static PostcardMark Chapter(PuzzleCatalog catalog, StoryChapter chapter)
    {
        if (chapter.subchapters == null || chapter.subchapters.Length == 0) return PostcardMark.None;
        bool perfect = true, hasPuzzle = false;
        foreach (var section in chapter.subchapters)
        {
            var mark = Section(catalog, section);
            if (mark == PostcardMark.None) return PostcardMark.None;
            if (catalog.Story.PuzzleIn(section) < 0) continue;
            hasPuzzle = true;
            perfect &= mark == PostcardMark.Perfect;
        }
        return hasPuzzle && perfect ? PostcardMark.Perfect : PostcardMark.Completed;
    }
    public static PostcardMark Story(PuzzleCatalog catalog)
    {
        if (catalog.Story == null || !StoryProgress.Completed(catalog)) return PostcardMark.None;
        bool hasPuzzle = false;
        for (int i = 0; i < catalog.Story.Count; i++)
        {
            if (catalog.Story[i].kind != StoryStepKind.Puzzle) continue;
            hasPuzzle = true;
            int puzzle = catalog.Story[i].puzzleIndex;
            if (Puzzle(catalog, puzzle, catalog[puzzle].StoryDifficulty) != PostcardMark.Perfect) return PostcardMark.Completed;
        }
        return hasPuzzle ? PostcardMark.Perfect : PostcardMark.Completed;
    }
}
