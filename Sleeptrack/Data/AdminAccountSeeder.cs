using Sleeptrack.Services;

namespace Sleeptrack.Data
{
    /// <summary>Crée le premier compte administrateur.</summary>
    public class AdminAccountSeeder
    {
        private readonly IUserService _users;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AdminAccountSeeder> _logger;

        public AdminAccountSeeder(IUserService users, IConfiguration configuration, ILogger<AdminAccountSeeder> logger)
        {
            _users = users;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            var email = _configuration["Seed:AdminEmail"]?.Trim();
            var password = _configuration["Seed:AdminPassword"];
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                _logger.LogInformation("Seed:AdminEmail / Seed:AdminPassword non configurés : aucun compte administrateur créé.");
                return;
            }

            if (await _users.EnsureAdministratorAsync(email, password))
            {
                _logger.LogInformation("Compte administrateur prêt : {Email}.", email);
            }
            else
            {
                _logger.LogWarning("Le compte administrateur {Email} n'a pas pu être créé (mot de passe d'au moins 8 caractères ?).", email);
            }
        }
    }
}
