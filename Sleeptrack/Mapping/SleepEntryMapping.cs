using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des nuits.</summary>
    public static class SleepEntryMapping
    {
        public static SleepEntryDto ToDto(this SleepEntry entry) => new()
        {
            Id = entry.Id ?? "",
            Date = entry.Date,
            BedTime = LocalTime(entry.BedTime),
            WakeTime = LocalTime(entry.WakeTime),
            SleepOnsetMinutes = entry.SleepOnsetMinutes,
            Awakenings = entry.Awakenings,
            QualityRating = entry.QualityRating,
            RefreshmentRating = entry.RefreshmentRating,
            Notes = entry.Notes,
            DreamJournal = entry.DreamJournal,
            CreatedAt = entry.CreatedAt
        };

        public static SleepEntry ToModel(this SleepEntryInputDto input, string userId)
        {
            var entry = new SleepEntry { UserId = userId, CreatedAt = DateTime.UtcNow };
            input.ApplyTo(entry);
            return entry;
        }

        public static void ApplyTo(this SleepEntryInputDto input, SleepEntry entry)
        {
            entry.Date = input.Date!.Value;
            entry.BedTime = StoredTime(input.BedTime!.Value);
            entry.WakeTime = StoredTime(input.WakeTime!.Value);
            entry.SleepOnsetMinutes = input.SleepOnsetMinutes;
            entry.Awakenings = input.Awakenings;
            entry.QualityRating = input.QualityRating;
            entry.RefreshmentRating = input.RefreshmentRating;
            entry.Notes = input.Notes;
            entry.DreamJournal = input.DreamJournal;
        }

        private static DateTime StoredTime(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

        private static DateTime LocalTime(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
    }
}
