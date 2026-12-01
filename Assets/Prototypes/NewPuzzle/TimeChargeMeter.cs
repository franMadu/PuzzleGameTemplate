using System;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    public sealed class TimeChargeMeter
    {
        public const int TotalSections = 8;
        public int PressesPerSection { get; }
        public double SecondsPerSection { get; }
        public int UsedRedemptions { get; private set; }
        public int ActiveSections => TotalSections - UsedRedemptions;
        public int ChargePresses { get; private set; }
        public int CompletedSections => ChargePresses / PressesPerSection;
        public double AvailableSeconds => CompletedSections * SecondsPerSection;
        public bool IsFull => ChargePresses >= ActiveSections * PressesPerSection;

        public TimeChargeMeter(int pressesPerSection, double secondsPerSection)
        {
            if (pressesPerSection < 1 || pressesPerSection > 100)
                throw new ArgumentOutOfRangeException(nameof(pressesPerSection));
            if (double.IsNaN(secondsPerSection) || double.IsInfinity(secondsPerSection) ||
                secondsPerSection <= 0 || secondsPerSection > 3600)
                throw new ArgumentOutOfRangeException(nameof(secondsPerSection));
            PressesPerSection = pressesPerSection;
            SecondsPerSection = secondsPerSection;
        }

        public double FillForSection(int index)
        {
            if (index < 0 || index >= ActiveSections) return 0;
            return Math.Max(0, Math.Min(1, (double)ChargePresses / PressesPerSection - index));
        }

        internal bool Charge()
        {
            if (IsFull) return false;
            ChargePresses++;
            return true;
        }

        internal double Redeem()
        {
            double seconds = AvailableSeconds;
            if (seconds <= 0) return 0;
            ChargePresses = 0; // Any partially filled section is discarded with the bar.
            UsedRedemptions++;
            return seconds;
        }

        internal void Reset()
        {
            ChargePresses = 0;
            UsedRedemptions = 0;
        }
    }
}
