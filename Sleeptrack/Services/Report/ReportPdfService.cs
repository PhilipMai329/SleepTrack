using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Sleeptrack.Models;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    public sealed record ReportPdfFile(byte[] Content, string FileName);

    /// <summary>PDF des rapports.</summary>
    public sealed class ReportPdfService
    {
        private const string Accent = "#7051ae";
        private const string Ink = "#182b36";
        private const string Muted = "#5b6670";
        private const string Line = "#d6d0ee";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IReportRepository _reports;
        private readonly IReportFileRepository _files;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly ILogger<ReportPdfService> _logger;

        static ReportPdfService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = false;
        }

        public ReportPdfService(
            IReportRepository reports,
            IReportFileRepository files,
            IStringLocalizer<SharedResource> localizer,
            ILogger<ReportPdfService> logger)
        {
            _reports = reports;
            _files = files;
            _localizer = localizer;
            _logger = logger;
        }

        public async Task<ReportPdfFile?> GetOrCreateAsync(string reportId, string userId)
        {
            var report = await _reports.GetByIdAsync(reportId);
            if (report is null || report.UserId != userId)
            {
                return null;
            }

            var path = PathFor(report);
            if (string.Equals(report.PdfPath, path, StringComparison.Ordinal))
            {
                try
                {
                    var stored = await _files.ReadAsync(path);
                    if (stored is not null)
                    {
                        return ToFile(report, stored);
                    }
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(exception,
                        "Could not read the stored PDF for report {ReportId}; generating it again.", report.Id);
                }
            }

            var content = Render(report);
            try
            {
                await _files.SaveAsync(path, content);
                var pathUpdated = await _reports.UpdatePdfPathAsync(report.Id!, path);
                if (!pathUpdated)
                {
                    throw new InvalidOperationException("The report PDF path could not be saved.");
                }

                report.PdfPath = path;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception,
                    "PDF generated for report {ReportId}, but could not be persisted.", report.Id);
            }

            return ToFile(report, content);
        }

        public byte[] Render(Report report)
        {
            var scores = ReadScores(report.ScoresJson);
            var recommendations = ReadRecommendations(report.RecommendationsJson);
            var period = T("Reports_Pdf_Period",
                report.DateRangeStart.ToString("d", CultureInfo.CurrentCulture),
                report.DateRangeEnd.ToString("d", CultureInfo.CurrentCulture));

            var document = Document.Create(container => container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.8f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style.FontSize(10).FontColor(Ink));

                page.Header().Column(column =>
                {
                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Text("SleepTrack").FontSize(20).Bold().FontColor(Accent);
                        row.RelativeItem().AlignRight().AlignBottom()
                            .Text($"{T("Reports_Pdf_Created")} {report.CreatedAt.ToLocalTime():g}")
                            .FontSize(9).FontColor(Muted);
                    });
                    column.Item().PaddingTop(6).Text(T("Reports_Pdf_Title")).FontSize(16).Bold();
                    column.Item().Text(period).FontColor(Muted);
                    column.Item().PaddingTop(8).LineHorizontal(1).LineColor(Line);
                });

                page.Content().PaddingVertical(14).Column(column =>
                {
                    column.Spacing(14);
                    if (scores is null)
                    {
                        column.Item().Text(T("Reports_Pdf_Unavailable"));
                    }
                    else
                    {
                        ComposeScores(column, scores);
                    }

                    if (recommendations.Count > 0)
                    {
                        column.Item().Column(section =>
                        {
                            section.Spacing(5);
                            section.Item().Element(SectionTitle).Text(T("Reports_Pdf_Recommendations"));
                            foreach (var recommendation in recommendations)
                            {
                                var translated = _localizer["Reports_Rec_" + recommendation];
                                var text = translated.ResourceNotFound ? recommendation : translated.Value;
                                section.Item().Row(row =>
                                {
                                    row.ConstantItem(14).Text("•").FontColor(Accent).Bold();
                                    row.RelativeItem().Text(text);
                                });
                            }
                        });
                    }

                    if (!string.IsNullOrWhiteSpace(report.AiSummaryText))
                    {
                        column.Item().Column(section =>
                        {
                            section.Item().Element(SectionTitle).Text(T("Reports_Pdf_Summary"));
                            section.Item().Text(report.AiSummaryText);
                        });
                    }
                });

                page.Footer().Element(footer =>
                {
                    footer.Column(column =>
                    {
                        column.Item().LineHorizontal(1).LineColor(Line);
                        column.Item().PaddingTop(6).AlignRight().Text(text =>
                        {
                            text.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                            text.Span(T("Reports_Pdf_Page") + " ");
                            text.CurrentPageNumber();
                            text.Span(" / ");
                            text.TotalPages();
                        });
                    });
                });
            }));

            return document
                .WithMetadata(new DocumentMetadata
                {
                    Title = $"{T("Reports_Pdf_Title")} — {period}",
                    Author = "SleepTrack"
                })
                .GeneratePdf();
        }

        private void ComposeScores(ColumnDescriptor column, ReportScoreData scores)
        {
            column.Item().Column(section =>
            {
                section.Spacing(6);
                section.Item().Element(SectionTitle).Text(T("Reports_Pdf_Scores"));
                section.Item().Text(T("Reports_Pdf_Scores_Caption", scores.Nights, scores.HabitDays))
                    .FontSize(9).FontColor(Muted);
                if (scores.AverageTotal.HasValue)
                {
                    section.Item().Text(text =>
                    {
                        text.Span(Number(scores.AverageTotal)).FontSize(26).Bold().FontColor(Accent);
                        text.Span(" / 100").FontSize(12).FontColor(Muted);
                    });
                }
                section.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                    });

                    ScoreRow(table, "Reports_Pdf_Total", scores.AverageTotal, 100);
                    ScoreRow(table, "Reports_Pdf_Duration", scores.AverageDuration, 40);
                    ScoreRow(table, "Reports_Pdf_Quality", scores.AverageQuality, 30);
                    ScoreRow(table, "Reports_Pdf_Routine", scores.AverageRoutine, 30);
                    if (scores.AverageHabit.HasValue)
                    {
                        ScoreRow(table, "Reports_Pdf_Habits", scores.AverageHabit, 100);
                    }
                });

                var trend = Trend(scores);
                var trendText = trend switch
                {
                    ReportTrend.Up => T("Reports_Pdf_Trend_Up", Number(scores.FirstHalfAverage), Number(scores.SecondHalfAverage)),
                    ReportTrend.Down => T("Reports_Pdf_Trend_Down", Number(scores.FirstHalfAverage), Number(scores.SecondHalfAverage)),
                    ReportTrend.Stable => T("Reports_Pdf_Trend_Stable", Number(scores.FirstHalfAverage), Number(scores.SecondHalfAverage)),
                    _ => T("Reports_Pdf_Trend_None")
                };
                section.Item().PaddingTop(4).Text(trendText);

                section.Item().PaddingTop(6).Row(row =>
                {
                    row.Spacing(12);
                    row.RelativeItem().Element(item => Highlight(
                        item, "Reports_Pdf_BestNight", scores.BestNight, scores.BestNightDate));
                    row.RelativeItem().Element(item => Highlight(
                        item, "Reports_Pdf_WorstNight", scores.WorstNight, scores.WorstNightDate));
                });

                if (scores.Daily.Count > 0)
                {
                    section.Item().PaddingTop(6).Text(T("Reports_Pdf_DailyScores"))
                        .FontSize(9).FontColor(Muted);
                    section.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderCell).Text(T("Reports_Pdf_Date"));
                            header.Cell().Element(HeaderCell).AlignRight().Text(T("Reports_Pdf_Total"));
                            header.Cell().Element(HeaderCell).AlignRight().Text(T("Reports_Pdf_Duration"));
                            header.Cell().Element(HeaderCell).AlignRight().Text(T("Reports_Pdf_Quality"));
                            header.Cell().Element(HeaderCell).AlignRight().Text(T("Reports_Pdf_Routine"));
                        });

                        foreach (var night in scores.Daily)
                        {
                            table.Cell().Element(Cell).Text(night.Date);
                            table.Cell().Element(Cell).AlignRight().Text($"{night.Total} / 100").Bold();
                            table.Cell().Element(Cell).AlignRight().Text($"{night.Duration} / 40");
                            table.Cell().Element(Cell).AlignRight().Text($"{night.Quality} / 30");
                            table.Cell().Element(Cell).AlignRight().Text($"{night.Routine} / 30");
                        }
                    });
                }
            });
        }

        private void Highlight(IContainer container, string label, int score, string? date)
        {
            container.Background("#f4f1fb").Padding(10).Column(column =>
            {
                column.Item().Text(T(label)).FontSize(9).FontColor(Muted);
                column.Item().Text($"{score} / 100").FontSize(14).Bold();
                if (!string.IsNullOrWhiteSpace(date))
                {
                    column.Item().Text(date).FontSize(9).FontColor(Muted);
                }
            });
        }

        private void ScoreRow(TableDescriptor table, string label, double? value, int maximum)
        {
            table.Cell().Element(Cell).Text(T(label));
            table.Cell().Element(Cell).AlignRight().Text($"{Number(value)} / {maximum}").Bold();
        }

        private ReportPdfFile ToFile(Report report, byte[] content)
        {
            var prefix = T("Reports_Pdf_FileName");
            var fileName = $"{prefix}-{report.DateRangeStart:yyyy-MM-dd}-{report.DateRangeEnd:yyyy-MM-dd}.pdf";
            return new ReportPdfFile(content, fileName);
        }

        private static string PathFor(Report report)
        {
            if (string.IsNullOrWhiteSpace(report.Id) || !MongoDB.Bson.ObjectId.TryParse(report.Id, out _))
            {
                throw new InvalidOperationException("A report must have a valid MongoDB id before its PDF can be stored.");
            }

            var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            if (language is not ("fr" or "en" or "es"))
            {
                language = "fr";
            }

            return $"{report.Id}/{language}.pdf";
        }

        private static ReportScoreData? ReadScores(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind != JsonValueKind.Object
                    || !document.RootElement.TryGetProperty("averageTotal", out _))
                {
                    return null;
                }

                return JsonSerializer.Deserialize<ReportScoreData>(json, JsonOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static List<string> ReadRecommendations(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        private static ReportTrend Trend(ReportScoreData scores)
        {
            if (!scores.FirstHalfAverage.HasValue || !scores.SecondHalfAverage.HasValue)
            {
                return ReportTrend.None;
            }

            var change = scores.SecondHalfAverage.Value - scores.FirstHalfAverage.Value;
            return change >= 5 ? ReportTrend.Up : change <= -5 ? ReportTrend.Down : ReportTrend.Stable;
        }

        private string T(string key, params object[] arguments) =>
            arguments.Length == 0 ? _localizer[key].Value : _localizer[key, arguments].Value;

        private static string Number(double? value) =>
            value.HasValue ? value.Value.ToString("0.#", CultureInfo.CurrentCulture) : "—";

        private static IContainer SectionTitle(IContainer container) =>
            container.PaddingBottom(6).DefaultTextStyle(style => style.FontSize(13).Bold().FontColor(Accent));

        private static IContainer Cell(IContainer container) =>
            container.BorderBottom(1).BorderColor(Line).PaddingVertical(4);

        private static IContainer HeaderCell(IContainer container) =>
            container.BorderBottom(1).BorderColor(Accent).PaddingVertical(4)
                .DefaultTextStyle(style => style.FontSize(9).Bold());

        private sealed class ReportScoreData
        {
            public int Nights { get; init; }
            public int HabitDays { get; init; }
            public double? AverageTotal { get; init; }
            public double? AverageDuration { get; init; }
            public double? AverageQuality { get; init; }
            public double? AverageRoutine { get; init; }
            public double? AverageHabit { get; init; }
            public int BestNight { get; init; }
            public string? BestNightDate { get; init; }
            public int WorstNight { get; init; }
            public string? WorstNightDate { get; init; }
            public double? FirstHalfAverage { get; init; }
            public double? SecondHalfAverage { get; init; }
            public List<ReportNightData> Daily { get; init; } = [];
        }

        private sealed class ReportNightData
        {
            public string Date { get; init; } = "";
            public int Total { get; init; }
            public int Duration { get; init; }
            public int Quality { get; init; }
            public int Routine { get; init; }
        }

        private enum ReportTrend
        {
            None,
            Up,
            Down,
            Stable
        }
    }
}
