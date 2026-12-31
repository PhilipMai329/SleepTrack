using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Export des données de l'utilisateur.</summary>
    public class UserDataExportService : IUserDataExportService
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly IUserDataRepository _repository;

        public UserDataExportService(IUserDataRepository repository)
        {
            _repository = repository;
        }

        public async Task<UserDataExportDownload?> ExportJsonAsync(string userId)
        {
            var data = await _repository.GetExportDataAsync(userId);
            if (data == null)
            {
                return null;
            }

            return new UserDataExportDownload(JsonSerializer.SerializeToUtf8Bytes(data, JsonOptions),
                "application/json", $"sleeptrack-export-{DateTime.UtcNow:yyyyMMdd}.json");
        }

        public async Task<UserDataExportDownload?> ExportCsvZipAsync(string userId)
        {
            var data = await _repository.GetExportDataAsync(userId);
            if (data == null)
            {
                return null;
            }

            using var output = new MemoryStream();
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                AddCsv(archive, "profile.csv", [data.Profile]);
                AddCsv(archive, "sleep-entries.csv", data.SleepEntries);
                AddCsv(archive, "habit-entries.csv", data.HabitEntries);
                AddCsv(archive, "sleep-scores.csv", data.SleepScores);
                AddCsv(archive, "credit-transactions.csv", data.CreditTransactions);
                AddCsv(archive, "orders.csv", data.Orders);
                AddCsv(archive, "reports.csv", data.Reports);
                AddCsv(archive, "articles.csv", data.Articles);
                AddCsv(archive, "friendships.csv", data.Friendships);
                AddCsv(archive, "messages.csv", data.Messages);
            }

            return new UserDataExportDownload(output.ToArray(), "application/zip",
                $"sleeptrack-export-{DateTime.UtcNow:yyyyMMdd}.zip");
        }

        private static void AddCsv<T>(ZipArchive archive, string entryName, IReadOnlyCollection<T> rows)
        {
            var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
            using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            var properties = typeof(T).GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .OrderBy(property => property.MetadataToken).ToArray();

            writer.WriteLine(string.Join(',', properties.Select(property => Escape(property.Name))));
            foreach (var row in rows)
            {
                writer.WriteLine(string.Join(',', properties.Select(property =>
                {
                    var value = property.GetValue(row);
                    var formatted = Format(value);
                    if (value is string && formatted.Length > 0
                        && formatted[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
                    {
                        formatted = "'" + formatted;
                    }

                    return Escape(formatted);
                })));
            }
        }

        private static string Format(object? value) => value switch
        {
            null => string.Empty,
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty,
            _ => value.ToString() ?? string.Empty
        };

        private static string Escape(string value)
        {
            if (!value.Contains(',') && !value.Contains('"') && !value.Contains('\r') && !value.Contains('\n'))
            {
                return value;
            }

            return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }
    }
}
