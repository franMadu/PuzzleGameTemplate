using System;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    public static class TimedPuzzleValidation
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/One Hand Puzzle/Prototypes/Validate Timed Puzzle")]
        public static void RunInEditor()
        {
            Run();
            UnityEngine.Debug.Log("Timed puzzle validation passed: boards, layout, timer, eight-section charge and limited time redemptions.");
        }
#endif

        public static void Run()
        {
            ValidateLayout();
            ValidateTimeCharge();
            foreach (int columns in new[] { 2, 3, 4, 5, 6, 7, 8 })
            foreach (int rows in new[] { 2, 3, 4, 5, 6, 7, 8 })
            for (int seed = 0; seed < 8; seed++)
            {
                var deal = PrototypeShuffle.Create(columns, rows, seed);
                var round = new TimedPuzzleRound(columns, rows, 120, seed);
                Require(round.State == RoundState.Ready && round.Remaining == 120, "Initial state");
                Require(!round.TryMove(deal.Solution[0], 0), "Input before start");
                round.Tick(999);
                Require(round.Remaining == 120, "Ready timer must remain stopped");
                round.Start(1000);
                round.Tick(1001.25);
                Require(round.Remaining == 118.75, "Elapsed real time");
                round.Start(1100);
                Require(!round.TryMove(-1, 1001.25) && !round.TryMove(columns * rows, 1001.25), "Invalid indices");
                Require(!round.TryMove(round.EmptyCell, 1001.25), "Empty cell is not a tile");
                int diagonal = round.EmptyCell - columns - 1;
                Require(!round.TryMove(diagonal, 1001.25), "Diagonal moves forbidden");
                for (int i = 0; i < deal.Solution.Length; i++)
                {
                    if (round.EmptyCell % columns == 0 && round.EmptyCell > 0)
                        Require(!round.CanMove(round.EmptyCell - 1), "No row wrap to left");
                    if (round.EmptyCell % columns == columns - 1 && round.EmptyCell < columns * rows - 1)
                        Require(!round.CanMove(round.EmptyCell + 1), "No row wrap to right");
                    Require(round.TryMove(deal.Solution[i], 1002 + i * 0.1), "Solving move");
                }
                Require(round.State == RoundState.Won && round.Moves == deal.Solution.Length, "Victory");
                double wonTime = round.Remaining;
                round.Tick(9000);
                Require(round.Remaining == wonTime && round.State == RoundState.Won, "Victory freezes timer");
                Require(!round.TryMove(columns * rows - 2, 9000), "Input after victory");

                round.Reset();
                Require(round.Moves == 0 && round.Remaining == 120 && round.State == RoundState.Ready, "Retry resets state");
                for (int i = 0; i < deal.Tiles.Length; i++) Require(round[i] == deal.Tiles[i], "Retry keeps board");
                round.Start(0);
                round.Tick(119.999);
                Require(round.State == RoundState.Running, "Before deadline");
                Require(!round.TryMove(deal.Solution[0], 120), "Input at deadline rejected");
                Require(round.State == RoundState.Lost && round.Remaining == 0 && round.Moves == 0, "Timeout");
                round.Tick(999);
                Require(round.Remaining == 0, "Timer never negative");

                round.Reset();
                round.Start(0);
                for (int i = 0; i < deal.Solution.Length - 1; i++)
                    Require(round.TryMove(deal.Solution[i], i * 0.1), "Setup final move");
                Require(!round.TryMove(deal.Solution[deal.Solution.Length - 1], 121), "Late solving move rejected");
                Require(round.State == RoundState.Lost, "Late solution is a loss");
            }
        }

        private static void ValidateTimeCharge()
        {
            var round = new TimedPuzzleRound(5, 3, 15, 42);
            var meter = round.TimeCharge;
            Require(meter.ActiveSections == 8 && meter.ChargePresses == 0, "Eight empty sections");
            Require(!round.TryCharge(0) && round.TryRedeemTime(0) == 0, "No charging or redeeming before start");
            round.Start(0);
            for (int i = 0; i < 4; i++) Require(round.TryCharge(1), "Partial charge");
            Require(meter.CompletedSections == 0 && Math.Abs(meter.FillForSection(0) - 0.8) < 0.00001, "Fractional section fill");
            Require(round.TryRedeemTime(1) == 0 && meter.ActiveSections == 8 && meter.ChargePresses == 4, "Incomplete bar cannot be redeemed");
            for (int i = 0; i < 3; i++) Require(round.TryCharge(1), "Fill section and fractional next");
            Require(meter.CompletedSections == 1 && Math.Abs(meter.FillForSection(1) - 0.4) < 0.00001, "Only complete sections count");
            Require(round.TryRedeemTime(1) == 3 && round.Remaining == 17, "Time added immediately");
            Require(meter.ActiveSections == 7 && meter.ChargePresses == 0 && meter.FillForSection(7) == 0, "Canje clears partial progress and locks one section");
            Require(round.TryRedeemTime(1) == 0 && meter.ActiveSections == 7, "Repeated redeem does not consume a section");
            round.Tick(17);
            Require(round.State == RoundState.Running && round.Remaining == 1, "Extended deadline");
            round.Tick(18);
            Require(round.State == RoundState.Lost && !round.TryCharge(18), "Extended deadline expires");

            round.Reset();
            Require(meter.ActiveSections == 8 && meter.ChargePresses == 0 && round.Remaining == 15, "Retry restores all eight sections");
            round.Start(0);
            double gained = 0;
            for (int capacity = 8; capacity >= 1; capacity--)
            {
                Require(meter.ActiveSections == capacity, "Capacity shrinks by one per redeem");
                for (int press = 0; press < capacity * meter.PressesPerSection; press++)
                    Require(round.TryCharge(1), "Fill remaining capacity");
                Require(meter.CompletedSections == capacity && meter.IsFull && !round.TryCharge(1), "Cannot overfill or charge locked sections");
                double reward = round.TryRedeemTime(1);
                Require(reward == capacity * 3, "More complete sections give more time");
                gained += reward;
                Require(meter.ChargePresses == 0 && meter.UsedRedemptions == 9 - capacity, "Each redeem empties bar and spends exactly one use");
            }
            Require(gained == 108 && round.Remaining == 122, "Total available time is finite");
            Require(meter.ActiveSections == 0 && meter.CompletedSections == 0 && !round.TryCharge(1) && round.TryRedeemTime(1) == 0,
                "After eighth redeem no more charging or extra time");

            round.Reset();
            round.Start(0);
            for (int i = 0; i < 5; i++) round.TryCharge(0);
            Require(round.TryRedeemTime(15) == 0 && round.State == RoundState.Lost && round.Remaining == 0,
                "Charged bar cannot revive an expired round");
            Require(meter.ActiveSections == 8 && meter.ChargePresses == 5, "Rejected late redeem does not mutate bar");

            var won = new TimedPuzzleRound(3, 3, 120, 0, 2, 7);
            won.Start(0);
            won.TryCharge(0);
            won.TryCharge(0);
            Require(won.TimeCharge.AvailableSeconds == 7, "Configurable charge and reward");
            foreach (int cell in PrototypeShuffle.Create(3, 3, 0).Solution) won.TryMove(cell, 1);
            Require(won.State == RoundState.Won && !won.TryCharge(1) && won.TryRedeemTime(1) == 0,
                "No charge or redeem after winning");
        }

        private static void ValidateLayout()
        {
            foreach (var image in new[] {
                new UnityEngine.Vector2Int(2560, 1440), new UnityEngine.Vector2Int(1440, 2560),
                new UnityEngine.Vector2Int(2048, 1536), new UnityEngine.Vector2Int(1536, 2048),
                new UnityEngine.Vector2Int(2048, 2048), new UnityEngine.Vector2Int(2048, 1024) })
            {
                var grid = PrototypeBoardLayout.SuggestGrid(image.x, image.y);
                if (image.x == 2560) Require(grid.x == 5 && grid.y == 3, "Landscape 5x3 suggestion");
                if (image.y == 2560) Require(grid.x == 3 && grid.y == 5, "Portrait 3x5 suggestion");
                if (image.x == 2048 && image.y == 1536) Require(grid.x == 4 && grid.y == 3, "4:3 suggestion");
                var available = new UnityEngine.Rect(60, 145, 1280, 620);
                var board = PrototypeBoardLayout.FitImage(available, image.x, image.y);
                Require(Math.Abs(board.width / board.height - (double)image.x / image.y) < 0.00001, "Full image aspect ratio");
                Require(board.xMin >= available.xMin - 0.001 && board.xMax <= available.xMax + 0.001 &&
                    board.yMin >= available.yMin - 0.001 && board.yMax <= available.yMax + 0.001, "Fit within viewport");
                double area = 0;
                for (int cell = 0; cell < grid.x * grid.y; cell++)
                {
                    var rect = PrototypeBoardLayout.TileRect(board, cell, grid.x, grid.y);
                    var uv = PrototypeBoardLayout.TileUV(cell, grid.x, grid.y);
                    Require(PrototypeBoardLayout.CellAt(board, rect.center, grid.x, grid.y) == cell, "Rectangular hit testing");
                    Require(uv.xMin >= 0 && uv.xMax <= 1.00001 && uv.yMin >= 0 && uv.yMax <= 1.00001, "UV bounds");
                    Require(Math.Abs(rect.width / rect.height - uv.width * image.x / (uv.height * image.y)) < 0.00001,
                        "Tile image must not stretch");
                    area += uv.width * uv.height;
                }
                Require(Math.Abs(area - 1) < 0.00001, "Tiles cover the entire image without cropping");
                Require(PrototypeBoardLayout.CellAt(board, new UnityEngine.Vector2(board.xMax + 1, board.y), grid.x, grid.y) == -1,
                    "Outside board rejected");
                Require(PrototypeBoardLayout.TileUV(0, grid.x, grid.y).yMax > 0.9999, "First tile starts at image top");
                Require(PrototypeBoardLayout.TileUV(grid.x * grid.y - 1, grid.x, grid.y).yMin == 0, "Final tile reaches bottom");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Timed puzzle: " + message);
        }
    }
}
