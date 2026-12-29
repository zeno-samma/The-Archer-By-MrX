namespace MrX
{
    /// <summary>
    /// How far the player is on the way to the next boss. One-room stages count waves, the others count rooms.
    /// Steps start from 1. BossStep is the next boss, or 0 when none is left. SectionStart is the first step after the previous boss.
    /// </summary>
    public readonly struct RunProgress
    {
        public readonly int Step, Total, BossStep, SectionStart;
        public readonly bool CountsRooms;

        public RunProgress(int step, int total, int bossStep, int sectionStart, bool countsRooms)
        {
            Step = step;
            Total = total;
            BossStep = bossStep;
            SectionStart = sectionStart;
            CountsRooms = countsRooms;
        }

        public bool IsBossStep => BossStep > 0 && Step == BossStep;

        /// <summary>From 0 to 1 on the way from the previous boss to the next one.</summary>
        public float PartToBoss => BossStep > 0
            ? (Step - SectionStart + 1) / (float)(BossStep - SectionStart + 1) : Step / (float)Total;

        public string Label(bool vi) =>
            (CountsRooms ? vi ? "Phòng" : "Room" : vi ? "Đợt" : "Wave") + $" {Step}/{Total}";

        public string BossLabel(bool vi)
        {
            if (BossStep <= 0) return "";
            int left = BossStep - Step;
            string unit = CountsRooms ? vi ? "phòng" : "room" : vi ? "đợt" : "wave";
            if (left <= 0) return vi ? $"Đang ở {unit} boss" : $"This is the boss {unit}";
            if (vi) return $"Còn {left} {unit} nữa đến boss";
            return $"{left} {unit}{(left == 1 ? "" : "s")} left until the boss";
        }
    }
}
