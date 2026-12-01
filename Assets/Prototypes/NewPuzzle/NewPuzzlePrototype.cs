using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    // All UI objects and button bindings are authored in NewPuzzlePrototype.unity.
    // Runtime code only updates state, image slices and moving tile positions.
    public sealed class NewPuzzlePrototype : MonoBehaviour
    {
        [SerializeField] private Texture2D puzzleImage;
        [SerializeField, Range(2, 8)] private int columns = 5;
        [SerializeField, Range(2, 8)] private int rows = 3;
        [SerializeField, Min(1)] private float timeLimitSeconds = 120;
        [SerializeField, Range(1, 100)] private int pressesPerSection = 5;
        [SerializeField, Range(0.1f, 60)] private float secondsPerSection = 3;
        [SerializeField] private RectTransform board;
        [SerializeField] private PrototypeTileView[] tiles;
        [SerializeField] private RawImage completedImage;
        [SerializeField] private Text timerText;
        [SerializeField] private Text messageText;
        [SerializeField] private Text gridText;
        [SerializeField] private Text chargeStatus;
        [SerializeField] private Text chargeCount;
        [SerializeField] private Text timeGainText;
        [SerializeField] private Text redeemLabel;
        [SerializeField] private Button characterButton;
        [SerializeField] private PrototypeCharacterSpeech characterSpeech;
        [SerializeField] private PrototypeCharacterJiggle characterJiggle;
        [SerializeField] private Button startButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button newBoardButton;
        [SerializeField] private Button redeemButton;
        [SerializeField] private PrototypeChargeBarGraphic chargeBar;
        private TimedPuzzleRound round;
        private PrototypeTileView grabbed;
        private Vector2 pointerStart;
        private Vector2 dragOrigin;
        private Vector2 dragDestination;
        private bool busy;
        private double lastCharacterClick = double.NegativeInfinity;
        private string lastTimeGain;
        private double Now => Time.realtimeSinceStartupAsDouble;

        private void Awake()
        {
            ValidateBindings();
        }

        private void Start()
        {
            // Awake can run before the board's AspectRatioFitter is enabled.
            // Resolve the canvas layout before calculating the first tile positions.
            Canvas.ForceUpdateCanvases();
            NewBoard();
        }

        public void ValidateBindings()
        {
            if (puzzleImage == null || board == null || completedImage == null || tiles == null ||
                tiles.Length != columns * rows - 1 || timerText == null || messageText == null ||
                gridText == null || chargeStatus == null || chargeCount == null || timeGainText == null ||
                redeemLabel == null || characterButton == null || characterSpeech == null || startButton == null ||
                retryButton == null || newBoardButton == null || redeemButton == null ||
                chargeBar == null || characterJiggle == null)
                throw new InvalidOperationException("The prototype scene must contain its complete UI, tiles and eight charge sections.");
            for (int i = 0; i < tiles.Length; i++)
                if (tiles[i] == null || tiles[i].Owner != this || tiles[i].CorrectCell != i)
                    throw new InvalidOperationException("Authored tile bindings are incomplete or out of order.");
        }

        private void Update()
        {
            if (round == null) return;
            round.Tick(Now);
            if (round.State != RoundState.Running)
            {
                CancelDrag();
                characterSpeech.ResetSpeech();
                characterJiggle.ResetJiggle();
            }
            RefreshUI();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            busy = false;
            CancelDrag();
            if (characterSpeech != null) characterSpeech.ResetSpeech();
            if (characterJiggle != null) characterJiggle.ResetJiggle();
        }

        private void OnApplicationFocus(bool focused) { if (!focused) CancelDrag(); }

        public void NewBoard()
        {
            StopAllCoroutines();
            busy = false;
            CancelDrag();
            round = new TimedPuzzleRound(columns, rows, Mathf.Max(1, timeLimitSeconds),
                UnityEngine.Random.Range(0, int.MaxValue), pressesPerSection, secondsPerSection);
            ResetPresentation();
        }

        public void StartRound()
        {
            round.Start(Now);
            RefreshUI();
        }

        public void RetryRound()
        {
            StopAllCoroutines();
            busy = false;
            CancelDrag();
            round.Reset();
            ResetPresentation();
        }

        private void ResetPresentation()
        {
            characterSpeech.ResetSpeech();
            characterJiggle.ResetJiggle();
            lastCharacterClick = double.NegativeInfinity;
            lastTimeGain = null;
            completedImage.texture = puzzleImage;
            completedImage.uvRect = new Rect(0, 0, 1, 1);
            for (int cell = 0; cell < round.CellCount; cell++)
            {
                int index = round[cell];
                if (index < 0) continue;
                var tile = tiles[index];
                tile.Cell = cell;
                tile.Image.texture = puzzleImage;
                tile.Image.uvRect = PrototypeBoardLayout.TileUV(index, columns, rows);
                tile.Rect.anchoredPosition = PositionFor(cell);
            }
            RefreshUI();
        }

        public void ChargeTime()
        {
            if (round.TryCharge(Now))
            {
                lastCharacterClick = Now;
                characterJiggle.Pulse();
                characterSpeech.TrySpeak();
            }
            RefreshUI();
        }

        public void RedeemTime()
        {
            double gain = round.TryRedeemTime(Now);
            if (gain > 0) lastTimeGain = $"Último canje: +{gain:0.#} s";
            RefreshUI();
        }

        internal Vector2 PositionFor(int cell) =>
            new Vector2((cell % columns + 0.5f) * board.rect.width / columns,
                -(cell / columns + 0.5f) * board.rect.height / rows);

        internal bool CanMove(PrototypeTileView tile)
        {
            round.Tick(Now);
            return !busy && grabbed == null && round.CanMove(tile.Cell);
        }

        internal void Move(PrototypeTileView tile)
        {
            if (!CanMove(tile)) return;
            CommitMove(tile);
        }

        private void CommitMove(PrototypeTileView tile)
        {
            int destination = round.EmptyCell;
            if (!round.TryMove(tile.Cell, Now)) { tile.Rect.anchoredPosition = PositionFor(tile.Cell); return; }
            tile.Cell = destination;
            StartCoroutine(Slide(tile, PositionFor(destination)));
            RefreshUI();
        }

        internal bool BeginDrag(PrototypeTileView tile, Vector2 pointer)
        {
            if (!CanMove(tile)) return false;
            grabbed = tile;
            pointerStart = pointer;
            dragOrigin = PositionFor(tile.Cell);
            dragDestination = PositionFor(round.EmptyCell);
            return true;
        }

        internal bool LocalPointer(Vector2 screenPoint, Camera eventCamera, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board, screenPoint, eventCamera, out point);

        internal void Drag(PrototypeTileView tile, Vector2 pointer)
        {
            round.Tick(Now);
            if (round.State != RoundState.Running) { CancelDrag(); return; }
            if (grabbed != tile) return;
            Vector2 direction = dragDestination - dragOrigin;
            float progress = Mathf.Clamp01(Vector2.Dot(pointer - pointerStart, direction) / direction.sqrMagnitude);
            tile.Rect.anchoredPosition = Vector2.Lerp(dragOrigin, dragDestination, progress);
        }

        internal void EndDrag(PrototypeTileView tile)
        {
            if (grabbed != tile) return;
            grabbed = null;
            float distance = Vector2.Distance(dragOrigin, dragDestination);
            if (Vector2.Distance(dragOrigin, tile.Rect.anchoredPosition) >= distance * 0.25f)
                CommitMove(tile);
            else StartCoroutine(Slide(tile, dragOrigin));
        }

        private void CancelDrag()
        {
            if (grabbed == null) return;
            grabbed.Rect.anchoredPosition = PositionFor(grabbed.Cell);
            grabbed = null;
        }

        private IEnumerator Slide(PrototypeTileView tile, Vector2 destination)
        {
            busy = true;
            Vector2 origin = tile.Rect.anchoredPosition;
            float elapsed = 0;
            while (elapsed < 0.16f)
            {
                elapsed += Time.unscaledDeltaTime;
                tile.Rect.anchoredPosition = Vector2.Lerp(origin, destination, Mathf.SmoothStep(0, 1, elapsed / 0.16f));
                yield return null;
            }
            tile.Rect.anchoredPosition = destination;
            busy = false;
            RefreshUI();
        }

        private void RefreshUI()
        {
            bool running = round.State == RoundState.Running;
            bool won = round.State == RoundState.Won;
            bool showCompleted = won && !busy;
            completedImage.gameObject.SetActive(showCompleted);
            foreach (var tile in tiles) tile.gameObject.SetActive(!showCompleted);
            int seconds = Mathf.CeilToInt((float)round.Remaining);
            timerText.text = $"Tiempo: {seconds / 60:00}:{seconds % 60:00}    Movimientos: {round.Moves}";
            timerText.color = seconds <= 10 ? new Color(1, 0.4f, 0.3f) : Color.white;
            messageText.text = round.State == RoundState.Ready
                ? "Pulsa Empezar. Ayame te ayudará a cargar la reserva de tiempo."
                : won ? "¡Puzle resuelto a tiempo!"
                : round.State == RoundState.Lost ? "Tiempo agotado. Puedes reintentar el mismo tablero."
                : "Ordena las piezas. Pulsa sobre Ayame si necesitas cargar la reserva.";
            gridText.text = $"{columns} columnas × {rows} filas · {round.CellCount - 1} piezas y un hueco · Prueba independiente";
            startButton.interactable = round.State == RoundState.Ready;
            retryButton.interactable = round.State != RoundState.Ready;
            var meter = round.TimeCharge;
            characterButton.interactable = running && !meter.IsFull;
            redeemButton.interactable = running && meter.CompletedSections > 0;
            redeemLabel.text = $"Canjear {meter.CompletedSections} secciones (+{meter.AvailableSeconds:0.#} s)";
            chargeStatus.text = meter.ActiveSections == 0 ? "Reserva agotada"
                : meter.IsFull ? "Barra llena: canjea para ganar tiempo"
                : Now - lastCharacterClick < 0.3 ? "¡Carga +1!" : "Pulsa sobre Ayame para cargar";
            chargeCount.text = $"{meter.CompletedSections} completas · {meter.ActiveSections}/8 disponibles";
            timeGainText.text = lastTimeGain ?? $"{meter.PressesPerSection} clics/sección · +{meter.SecondsPerSection:0.#} s/sección";
            chargeBar.SetCharge((float)meter.ChargePresses / meter.PressesPerSection, meter.ActiveSections);
        }
    }
}
