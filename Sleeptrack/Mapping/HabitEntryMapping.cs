using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des habitudes.</summary>
    public static class HabitEntryMapping
    {
        public static HabitEntryDto ToDto(this HabitEntry entry, int habitScore) => new()
        {
            Id = entry.Id ?? "",
            Date = entry.Date,
            CaffeineLastTime = entry.CaffeineLastTime,
            AlcoholDrinks = entry.AlcoholDrinks,
            ScreenMinutesBeforeBed = entry.ScreenMinutesBeforeBed,
            ExerciseMinutes = entry.ExerciseMinutes,
            StressLevel = entry.StressLevel,
            NapMinutes = entry.NapMinutes,
            Notes = entry.Notes,
            HabitScore = habitScore,
            CreatedAt = entry.CreatedAt
        };

        public static HabitEntry ToModel(this HabitEntryInputDto input, string userId)
        {
            var entry = new HabitEntry { UserId = userId, CreatedAt = DateTime.UtcNow };
            input.ApplyTo(entry);
            return entry;
        }

        public static void ApplyTo(this HabitEntryInputDto input, HabitEntry entry)
        {
            entry.Date = input.Date!.Value;
            entry.CaffeineLastTime = input.CaffeineLastTime;
            entry.AlcoholDrinks = input.AlcoholDrinks;
            entry.ScreenMinutesBeforeBed = input.ScreenMinutesBeforeBed;
            entry.ExerciseMinutes = input.ExerciseMinutes;
            entry.StressLevel = input.StressLevel;
            entry.NapMinutes = input.NapMinutes;
            entry.Notes = input.Notes;
        }
    }
}
