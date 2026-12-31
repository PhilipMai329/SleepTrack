using Bogus;
using MongoDB.Bson;
using MongoDB.Driver;
using Sleeptrack.Models;

namespace Sleeptrack.Data
{
    /// <summary>Données de démonstration générées.</summary>
    public class DatabaseSeeder
    {
        private readonly MongoDbContext _context;

        public const string DemoLinkUrl = "https://www.cdc.gov/sleep/about/index.html";

        private static string PicsumImage(string kind, int index) => $"https://picsum.photos/seed/sleeptrack-{kind}-{index + 1}/640/480";

        private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

        public DatabaseSeeder(MongoDbContext context)
        {
            _context = context;
        }

        public async Task SeedAsync()
        {
            if (await _context.Users.EstimatedDocumentCountAsync() > 0)
            {
                return;
            }

            Randomizer.Seed = new Random(20261111);

            var userFaker = new Faker<User>("fr")
                .RuleFor(u => u.Id, _ => ObjectId.GenerateNewId().ToString())
                .RuleFor(u => u.Email, (f, u) => $"{f.Internet.UserName().ToLowerInvariant()}.{f.IndexFaker}@exemple.test")
                .RuleFor(u => u.PasswordHash, f => f.Internet.Password(length: 16))
                .RuleFor(u => u.DateOfBirth, f => DateOnly.FromDateTime(
                    f.Date.Between(DateTime.UtcNow.AddYears(-60), DateTime.UtcNow.AddYears(-18))))
                .RuleFor(u => u.TimeZone, f => f.PickRandom(
                    "America/Toronto", "America/Montreal", "Europe/Paris", "America/New_York"))
                .RuleFor(u => u.TargetSleepHours, f => Math.Round(f.Random.Decimal(6.0m, 9.0m), 1))
                .RuleFor(u => u.Goal, f => f.Lorem.Sentence(wordCount: 10))
                .RuleFor(u => u.CreatedAt, f => DateTime.SpecifyKind(
                    f.Date.Past(1), DateTimeKind.Utc));

            var users = userFaker.Generate(5);
            await _context.Users.InsertManyAsync(users);

            var equipmentFaker = new Faker<Equipment>("fr")
                .RuleFor(e => e.Id, _ => ObjectId.GenerateNewId().ToString())
                .RuleFor(e => e.Name, f => Capitalize(string.Join(" ", f.Lorem.Words(3))))
                .RuleFor(e => e.Description, f => f.Lorem.Sentence(wordCount: 18))
                .RuleFor(e => e.ImageUrl, f => PicsumImage("equipement", f.IndexFaker))
                .RuleFor(e => e.AffiliateUrl, _ => DemoLinkUrl)
                .RuleFor(e => e.Category, f => f.PickRandom<EquipmentCategory>())
                .RuleFor(e => e.DisplayOrder, f => f.Random.Int(0, 100));

            var equipments = equipmentFaker.Generate(8);
            await _context.Equipments.InsertManyAsync(equipments);

            var sleepEntries = new List<SleepEntry>();
            var habitEntries = new List<HabitEntry>();
            var sleepScores = new List<SleepScore>();
            var reports = new List<Report>();
            var orders = new List<Order>();
            var creditTransactions = new List<CreditTransaction>();
            var articles = new List<Article>();

            var dateFaker = new Faker();
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            List<DateOnly> DistinctRecentDates() => dateFaker.Random
                .Shuffle(Enumerable.Range(1, 30))
                .Take(10)
                .Select(daysAgo => today.AddDays(-daysAgo))
                .ToList();

            foreach (var user in users)
            {
                var nightDates = DistinctRecentDates();
                var habitDates = DistinctRecentDates();
                var sleepFaker = new Faker<SleepEntry>("fr")
                    .RuleFor(s => s.Id, _ => ObjectId.GenerateNewId().ToString())
                    .RuleFor(s => s.UserId, _ => user.Id)
                    .RuleFor(s => s.Date, f => nightDates[f.IndexFaker])
                    .RuleFor(s => s.BedTime, (f, s) =>
                    {
                        var bed = s.Date.ToDateTime(
                            new TimeOnly(f.Random.Int(21, 23), f.Random.Int(0, 59)));
                        return DateTime.SpecifyKind(bed, DateTimeKind.Utc);
                    })
                    .RuleFor(s => s.WakeTime, (f, s) =>
                        s.BedTime.AddHours(f.Random.Int(6, 9))
                                 .AddMinutes(f.Random.Int(0, 59)))
                    .RuleFor(s => s.SleepOnsetMinutes, f => f.Random.Int(5, 60))
                    .RuleFor(s => s.Awakenings, f => f.Random.Int(0, 5))
                    .RuleFor(s => s.QualityRating, f => f.Random.Int(1, 10))
                    .RuleFor(s => s.RefreshmentRating, f => f.Random.Int(1, 10))
                    .RuleFor(s => s.Notes, f => f.Lorem.Sentence())
                    .RuleFor(s => s.DreamJournal, f => f.Lorem.Paragraph())
                    .RuleFor(s => s.CreatedAt, f => DateTime.SpecifyKind(
                        f.Date.Recent(30), DateTimeKind.Utc));
                sleepEntries.AddRange(sleepFaker.Generate(10));

                var habitFaker = new Faker<HabitEntry>("fr")
                    .RuleFor(h => h.Id, _ => ObjectId.GenerateNewId().ToString())
                    .RuleFor(h => h.UserId, _ => user.Id)
                    .RuleFor(h => h.Date, f => habitDates[f.IndexFaker])
                    .RuleFor(h => h.CaffeineLastTime, f => f.Random.Int(0, 12))
                    .RuleFor(h => h.AlcoholDrinks, f => f.Random.Int(0, 5))
                    .RuleFor(h => h.ScreenMinutesBeforeBed, f => f.Random.Int(0, 180))
                    .RuleFor(h => h.ExerciseMinutes, f => f.Random.Int(0, 120))
                    .RuleFor(h => h.StressLevel, f => f.Random.Int(1, 10))
                    .RuleFor(h => h.NapMinutes, f => f.Random.Int(0, 60))
                    .RuleFor(h => h.Notes, f => f.Lorem.Sentence())
                    .RuleFor(h => h.CreatedAt, f => DateTime.SpecifyKind(
                        f.Date.Recent(30), DateTimeKind.Utc));
                habitEntries.AddRange(habitFaker.Generate(10));

                var scoreFaker = new Faker<SleepScore>("fr")
                    .RuleFor(ss => ss.Id, _ => ObjectId.GenerateNewId().ToString())
                    .RuleFor(ss => ss.UserId, _ => user.Id)
                    .RuleFor(ss => ss.Date, f => nightDates[f.IndexFaker])
                    .RuleFor(ss => ss.DurationScore, f => f.Random.Int(0, 40))
                    .RuleFor(ss => ss.QualityScore, f => f.Random.Int(0, 30))
                    .RuleFor(ss => ss.RoutineScore, f => f.Random.Int(0, 30))
                    .RuleFor(ss => ss.HabitScore, f => f.Random.Int(0, 100))
                    .RuleFor(ss => ss.TotalScore, (f, ss) =>
                        ss.DurationScore + ss.QualityScore + ss.RoutineScore)
                    .RuleFor(ss => ss.ComponentsJson,
                        "{\"duration\":0,\"quality\":0,\"routine\":0}");
                sleepScores.AddRange(scoreFaker.Generate(10));

                var reportFaker = new Faker<Report>("fr")
                    .RuleFor(r => r.Id, _ => ObjectId.GenerateNewId().ToString())
                    .RuleFor(r => r.UserId, _ => user.Id)
                    .RuleFor(r => r.DateRangeStart, f => DateOnly.FromDateTime(f.Date.Recent(60)))
                    .RuleFor(r => r.DateRangeEnd, (f, r) => r.DateRangeStart.AddDays(7))
                    .RuleFor(r => r.ScoresJson, "{\"avg\":75}")
                    .RuleFor(r => r.RecommendationsJson, "{\"tips\":[]}")
                    .RuleFor(r => r.PdfPath, f => $"/reports/{Guid.NewGuid()}.pdf")
                    .RuleFor(r => r.AiSummaryText, f => f.Lorem.Paragraph())
                    .RuleFor(r => r.CreatedAt, f => DateTime.SpecifyKind(
                        f.Date.Recent(60), DateTimeKind.Utc));
                var userReports = reportFaker.Generate(2);
                reports.AddRange(userReports);

                var orderFaker = new Faker<Order>("fr")
                    .RuleFor(o => o.Id, _ => ObjectId.GenerateNewId().ToString())
                    .RuleFor(o => o.UserId, _ => user.Id)
                    .RuleFor(o => o.StripeSessionId, f => $"cs_test_{f.Random.AlphaNumeric(24)}")
                    .RuleFor(o => o.AmountUsd, f => Math.Round(f.Random.Decimal(4.99m, 49.99m), 2))
                    .RuleFor(o => o.Status, _ => OrderStatus.Paid)
                    .RuleFor(o => o.CreditsGranted, f => f.PickRandom(10, 25, 50, 100))
                    .RuleFor(o => o.CreatedAt, f => DateTime.SpecifyKind(
                        f.Date.Recent(60), DateTimeKind.Utc));
                var order = orderFaker.Generate();
                orders.Add(order);

                creditTransactions.Add(new CreditTransaction
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    UserId = user.Id,
                    Type = CreditTransactionType.FreeGrant,
                    Amount = 10,
                    Balance = 10,
                    CreatedAt = user.CreatedAt
                });
                creditTransactions.Add(new CreditTransaction
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    UserId = user.Id,
                    Type = CreditTransactionType.Purchase,
                    Amount = order.CreditsGranted,
                    Balance = 10 + order.CreditsGranted,
                    CreatedAt = order.CreatedAt,
                    ReferenceId = order.Id
                });
                creditTransactions.Add(new CreditTransaction
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    UserId = user.Id,
                    Type = CreditTransactionType.Spend,
                    Amount = -5,
                    Balance = 5 + order.CreditsGranted,
                    CreatedAt = userReports[0].CreatedAt,
                    ReferenceId = userReports[0].Id
                });

                var articleFaker = new Faker<Article>("fr")
                    .RuleFor(a => a.Id, _ => ObjectId.GenerateNewId().ToString())
                    .RuleFor(a => a.AuthorUserId, _ => user.Id)
                    .RuleFor(a => a.Title, f => f.Lorem.Sentence(wordCount: 5))
                    .RuleFor(a => a.Slug, f => f.Lorem.Slug())
                    .RuleFor(a => a.Type, f => f.PickRandom<ArticleType>())
                    .RuleFor(a => a.Summary, f => f.Lorem.Sentence(wordCount: 15))
                    .RuleFor(a => a.Body, f => f.Lorem.Paragraphs(3))
                    .RuleFor(a => a.CoverImageUrl, _ => PicsumImage("article", articles.Count))
                    .RuleFor(a => a.Tags, f => string.Join(",", f.Lorem.Words(4)))
                    .RuleFor(a => a.PublishedAt, f => DateTime.SpecifyKind(
                        f.Date.Recent(60), DateTimeKind.Utc));
                articles.Add(articleFaker.Generate());
            }

            await _context.SleepEntries.InsertManyAsync(sleepEntries);
            await _context.HabitEntries.InsertManyAsync(habitEntries);
            await _context.SleepScores.InsertManyAsync(sleepScores);
            await _context.Reports.InsertManyAsync(reports);
            await _context.Orders.InsertManyAsync(orders);
            await _context.CreditTransactions.InsertManyAsync(creditTransactions);
            await _context.Articles.InsertManyAsync(articles);
        }
    }
}
