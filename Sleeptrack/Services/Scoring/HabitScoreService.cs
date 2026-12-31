using Sleeptrack.Models;

namespace Sleeptrack.Services
{
    /// <summary>Calcul du score d'habitudes.</summary>
    public class HabitScoreService
    {
        public int Calculate(HabitEntry entry)
        {
            return CaffeineScore(entry.CaffeineLastTime)
                 + AlcoholScore(entry.AlcoholDrinks)
                 + ScreenScore(entry.ScreenMinutesBeforeBed)
                 + ExerciseScore(entry.ExerciseMinutes)
                 + StressScore(entry.StressLevel);
        }

        public int CaffeineScore(int hoursBeforeBed)
        {
            if (hoursBeforeBed >= 6) return 20;
            if (hoursBeforeBed <= 1) return 0;
            return Arrondir(20.0 * (hoursBeforeBed - 1) / 5);
        }

        public int AlcoholScore(int drinks)
        {
            return Math.Max(0, 20 - 7 * drinks);
        }

        public int ScreenScore(int minutes)
        {
            if (minutes <= 15) return 20;
            if (minutes >= 120) return 0;
            return Arrondir(20.0 * (120 - minutes) / (120 - 15));
        }

        public int ExerciseScore(int minutes)
        {
            return Math.Min(20, Arrondir(20.0 * minutes / 30));
        }

        public int StressScore(int level)
        {
            return Arrondir(20.0 * (10 - level) / 9);
        }

        private static int Arrondir(double value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }
}
