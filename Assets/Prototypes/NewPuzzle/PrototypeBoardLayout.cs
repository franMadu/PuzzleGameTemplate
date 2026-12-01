using UnityEngine;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    public static class PrototypeBoardLayout
    {
        // Keep the short side at three cells, then approximate the image ratio.
        // Individual tiles may be rectangular: preserving the entire image takes priority.
        public static Vector2Int SuggestGrid(int imageWidth, int imageHeight)
        {
            float aspect = (float)Mathf.Max(1, imageWidth) / Mathf.Max(1, imageHeight);
            return aspect >= 1
                ? new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(3 * aspect), 3, 8), 3)
                : new Vector2Int(3, Mathf.Clamp(Mathf.RoundToInt(3 / aspect), 3, 8));
        }

        public static Rect FitImage(Rect available, int imageWidth, int imageHeight)
        {
            float aspect = (float)Mathf.Max(1, imageWidth) / Mathf.Max(1, imageHeight);
            float width = Mathf.Min(available.width, available.height * aspect);
            float height = width / aspect;
            return new Rect(available.center.x - width / 2, available.center.y - height / 2, width, height);
        }

        public static Rect TileRect(Rect board, int cell, int columns, int rows)
        {
            float width = board.width / columns;
            float height = board.height / rows;
            return new Rect(board.x + cell % columns * width, board.y + cell / columns * height, width, height);
        }

        public static Rect TileUV(int tile, int columns, int rows) =>
            new Rect((float)(tile % columns) / columns, (float)(rows - 1 - tile / columns) / rows,
                1f / columns, 1f / rows);

        public static int CellAt(Rect board, Vector2 point, int columns, int rows)
        {
            if (!board.Contains(point)) return -1;
            return Mathf.FloorToInt((point.y - board.y) * rows / board.height) * columns +
                Mathf.FloorToInt((point.x - board.x) * columns / board.width);
        }
    }
}
