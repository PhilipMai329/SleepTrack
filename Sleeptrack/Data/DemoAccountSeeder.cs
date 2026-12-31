using Sleeptrack.Dtos;
using Sleeptrack.Models;
using Sleeptrack.Repositories;
using Sleeptrack.Services;

namespace Sleeptrack.Data
{
    /// <summary>Comptes de démonstration.</summary>
    public class DemoAccountSeeder
    {
        public const string Email = "demo@sleeptrack.test";
        public const string Password = "Demo1234!";

        private readonly IUserRepository _users;
        private readonly IUserService _accounts;
        private readonly ISleepEntryService _sleepEntries;
        private readonly IHabitEntryService _habitEntries;
        private readonly IOrderRepository _orders;
        private readonly ICreditTransactionService _credits;
        private readonly IReportService _reports;
        private readonly IHostEnvironment _environment;

        public DemoAccountSeeder(IUserRepository users, IUserService accounts, ISleepEntryService sleepEntries,
            IHabitEntryService habitEntries, IOrderRepository orders, ICreditTransactionService credits,
            IReportService reports, IHostEnvironment environment)
        {
            _users = users;
            _accounts = accounts;
            _sleepEntries = sleepEntries;
            _habitEntries = habitEntries;
            _orders = orders;
            _credits = credits;
            _reports = reports;
            _environment = environment;
        }

        public async Task SeedAsync()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var random = new Random(42);

            if (_environment.IsDevelopment())
            {
                var admin = await RegisterAsync("admin@sleeptrack.test", "Admin123!", new DateOnly(1990, 1, 1), 8m, "Gérer le site");
                if (admin != null)
                {
                    await _users.UpdateRoleAsync(admin, Roles.Administrateur);
                }

                await SeedMockUsersAsync(today);
            }

            var test = await RegisterAsync("test@sleeptrack.test", "Test123!", new DateOnly(2000, 5, 12), 8m, "Mieux dormir");
            if (test != null)
            {
                await AddNightsAsync(test, 14, today, random);

                var order = await AddOrderAsync(test, OrderStatus.Paid, today.AddDays(-10));
                await _credits.AddPurchaseAsync(test, order.CreditsGranted, order.Id!);
                await _reports.GenerateAsync(test, today.AddDays(-14), today.AddDays(-1), today);
            }

            var marie = await RegisterAsync("marie@sleeptrack.test", "Marie123!", new DateOnly(1998, 11, 3), 7.5m, "Réduire le stress");
            if (marie != null)
            {
                await AddNightsAsync(marie, 7, today, random);
                await AddOrderAsync(marie, OrderStatus.Pending, today.AddDays(-1));
            }

            var demo = await RegisterAsync(Email, Password, new DateOnly(2000, 5, 12), 8m, "Mieux dormir");
            if (demo != null)
            {
                await AddNightsAsync(demo, 14, today, random);
            }
        }

        private async Task SeedMockUsersAsync(DateOnly today)
        {
            var random = new Random(2026);
            foreach (var mock in MockUsers)
            {
                var userId = await RegisterAsync(mock.Email, MockPassword, mock.Birth, mock.TargetHours, mock.Goal, mock.TimeZone);
                if (userId != null)
                {
                    await AddNightsAsync(userId, mock.Nights, today, random);
                }
            }
        }

        public const string MockPassword = "Mock123!";

        private sealed record MockUser(string Email, DateOnly Birth, decimal TargetHours, string Goal,
            string TimeZone, int Nights);

        private static readonly MockUser[] MockUsers =
        [
            new("julie.tremblay@sleeptrack.test", new DateOnly(1995, 3, 14), 8m, "Me coucher avant 23 h", "America/Toronto", 30),
            new("olivier.gagnon@sleeptrack.test", new DateOnly(1988, 7, 2), 7.5m, "Moins de café l'après-midi", "America/Toronto", 21),
            new("camille.roy@sleeptrack.test", new DateOnly(2001, 10, 27), 8.5m, "Mieux dormir pendant les examens", "America/Toronto", 14),
            new("gabriel.cote@sleeptrack.test", new DateOnly(1979, 1, 9), 7m, "Me réveiller reposé", "America/Toronto", 28),
            new("lea.bouchard@sleeptrack.test", new DateOnly(1999, 5, 18), 8m, "Réduire les écrans le soir", "America/Toronto", 10),
            new("samuel.gauthier@sleeptrack.test", new DateOnly(1992, 12, 3), 7.5m, "Garder un horaire régulier", "America/Toronto", 25),
            new("florence.morin@sleeptrack.test", new DateOnly(1985, 8, 22), 7m, "Gérer le stress au travail", "America/Toronto", 18),
            new("william.lavoie@sleeptrack.test", new DateOnly(2003, 2, 11), 9m, "Arrêter les siestes tardives", "America/Toronto", 7),
            new("rosalie.fortin@sleeptrack.test", new DateOnly(1997, 6, 30), 8m, "Faire plus d'exercice", "America/Halifax", 22),
            new("thomas.pelletier@sleeptrack.test", new DateOnly(1983, 4, 5), 7.5m, "Dormir malgré les quarts de soir", "America/Toronto", 12),
            new("chloe.dubois@sleeptrack.test", new DateOnly(1994, 9, 16), 8m, "Moins d'alcool en semaine", "Europe/Paris", 30),
            new("lucas.martin@sleeptrack.test", new DateOnly(1990, 11, 8), 7.5m, "Me lever à la même heure", "Europe/Paris", 16),
            new("manon.lefebvre@sleeptrack.test", new DateOnly(1976, 3, 29), 7m, "Retrouver un sommeil profond", "Europe/Paris", 20),
            new("hugo.bernard@sleeptrack.test", new DateOnly(2000, 1, 21), 8m, "Couper le téléphone à 22 h", "Europe/Paris", 9),
            new("sofia.garcia@sleeptrack.test", new DateOnly(1996, 7, 12), 8m, "Dormir mieux en été", "Europe/Madrid", 26),
            new("mateo.rodriguez@sleeptrack.test", new DateOnly(1987, 10, 4), 7.5m, "Réduire la caféine", "Europe/Madrid", 15),
            new("lucia.fernandez@sleeptrack.test", new DateOnly(1993, 2, 25), 8.5m, "Me détendre avant le coucher", "Europe/Madrid", 11),
            new("diego.martinez@sleeptrack.test", new DateOnly(1981, 5, 7), 7m, "Mieux récupérer après le sport", "America/Mexico_City", 24),
            new("valentina.lopez@sleeptrack.test", new DateOnly(2002, 8, 19), 9m, "Moins de siestes", "America/Bogota", 8),
            new("alejandro.sanchez@sleeptrack.test", new DateOnly(1991, 12, 31), 7.5m, "Suivre mes habitudes chaque jour", "America/Argentina/Buenos_Aires", 19)
        ];

        private async Task<string?> RegisterAsync(string email, string password, DateOnly birth, decimal targetHours, string goal,
            string timeZone = "America/Toronto")
        {
            if (await _users.FindByEmailAsync(email) != null)
            {
                return null;
            }

            var registered = await _accounts.RegisterAsync(new RegisterInputDto
            {
                Email = email,
                Password = password,
                DateOfBirth = birth,
                TimeZone = timeZone,
                TargetSleepHours = targetHours,
                Goal = goal
            });
            return registered.Status == ServiceStatus.Ok ? registered.Value!.User.Id : null;
        }

        private async Task AddNightsAsync(string userId, int days, DateOnly today, Random random)
        {
            for (int daysAgo = days; daysAgo >= 1; daysAgo--)
            {
                var date = today.AddDays(-daysAgo);
                await _sleepEntries.CreateAsync(userId, new SleepEntryInputDto
                {
                    Date = date,
                    BedTime = date.AddDays(-1).ToDateTime(new TimeOnly(22, 0)).AddMinutes(random.Next(0, 90)),
                    WakeTime = date.ToDateTime(new TimeOnly(6, 0)).AddMinutes(random.Next(0, 120)),
                    SleepOnsetMinutes = random.Next(5, 40),
                    Awakenings = random.Next(0, 4),
                    QualityRating = random.Next(4, 11),
                    RefreshmentRating = random.Next(4, 11)
                });
                await _habitEntries.CreateAsync(userId, new HabitEntryInputDto
                {
                    Date = date,
                    CaffeineLastTime = random.Next(2, 10),
                    AlcoholDrinks = random.Next(0, 3),
                    ScreenMinutesBeforeBed = random.Next(0, 120),
                    ExerciseMinutes = random.Next(0, 60),
                    StressLevel = random.Next(1, 8),
                    NapMinutes = random.Next(0, 30)
                });
            }
        }

        private async Task<Order> AddOrderAsync(string userId, OrderStatus status, DateOnly date)
        {
            var order = new Order
            {
                Id = _orders.NewId(),
                UserId = userId,
                StripeSessionId = $"cs_test_sample_{userId}",
                AmountUsd = OrderService.CreditPackPriceUsd,
                CreditsGranted = OrderService.CreditPackCredits,
                Status = status,
                CreatedAt = DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc)
            };
            await _orders.AddAsync(order);
            return order;
        }
    }
}
