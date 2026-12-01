using System;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    public enum RoundState { Ready, Running, Won, Lost }

    // Pure round logic: no scenes, game sessions or saved progress.
    public sealed class TimedPuzzleRound
    {
        private readonly int[] initial;
        private readonly int[] cells;
        private readonly double duration;
        private double deadline;
        private int empty;
        public int Columns { get; }
        public int Rows { get; }
        public int CellCount => cells.Length;
        public int Moves { get; private set; }
        public double Remaining { get; private set; }
        public RoundState State { get; private set; }
        public int EmptyCell => empty;
        public TimeChargeMeter TimeCharge { get; }
        public int this[int cell] => cells[cell];

        public TimedPuzzleRound(int columns, int rows, double seconds, int seed,
            int pressesPerSection = 5, double secondsPerSection = 3)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            TimeCharge = new TimeChargeMeter(pressesPerSection, secondsPerSection);
            initial = PrototypeShuffle.Create(columns, rows, seed).Tiles;
            cells = new int[initial.Length];
            Columns = columns;
            Rows = rows;
            duration = seconds;
            Reset();
        }

        public void Reset()
        {
            Array.Copy(initial, cells, cells.Length);
            empty = Array.IndexOf(cells, -1);
            Moves = 0;
            Remaining = duration;
            State = RoundState.Ready;
            TimeCharge.Reset();
        }

        public void Start(double now)
        {
            if (State != RoundState.Ready) return;
            deadline = now + duration;
            State = RoundState.Running;
        }

        public void Tick(double now)
        {
            if (State != RoundState.Running) return;
            Remaining = Math.Max(0, Math.Min(Remaining, deadline - now));
            if (Remaining <= 0) State = RoundState.Lost;
        }

        public bool CanMove(int cell) => State == RoundState.Running && cell >= 0 &&
            cell < cells.Length && cells[cell] >= 0 &&
            Math.Abs(cell / Columns - empty / Columns) + Math.Abs(cell % Columns - empty % Columns) == 1;

        public bool TryCharge(double now)
        {
            Tick(now);
            return State == RoundState.Running && TimeCharge.Charge();
        }

        public double TryRedeemTime(double now)
        {
            Tick(now);
            if (State != RoundState.Running) return 0;
            double seconds = TimeCharge.Redeem();
            deadline += seconds;
            Remaining += seconds;
            return seconds;
        }

        public bool TryMove(int cell, double now)
        {
            Tick(now); // A solving move at or after the deadline must still lose.
            if (!CanMove(cell)) return false;
            cells[empty] = cells[cell];
            cells[cell] = -1;
            empty = cell;
            Moves++;
            for (int i = 0; i < cells.Length - 1; i++)
                if (cells[i] != i) return true;
            if (empty == cells.Length - 1) State = RoundState.Won;
            return true;
        }
    }
}
