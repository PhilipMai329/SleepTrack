using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Inscription, connexion et profil.</summary>
    public class UserService : IUserService
    {
        private readonly IUserRepository _users;
        private readonly ISleepEntryRepository _sleepEntries;
        private readonly ICreditTransactionService _credits;
        private readonly ScoringService _scoring;
        private readonly ITokenService _tokens;
        private readonly IGoogleTokenValidator _google;

        public UserService(IUserRepository users, ISleepEntryRepository sleepEntries,
            ICreditTransactionService credits, ScoringService scoring, ITokenService tokens, IGoogleTokenValidator google)
        {
            _users = users;
            _sleepEntries = sleepEntries;
            _credits = credits;
            _scoring = scoring;
            _tokens = tokens;
            _google = google;
        }

        public async Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterInputDto input)
        {
            var errors = ValidateProfile(input);
            var email = input.Email.Trim().ToLowerInvariant();
            if (await _users.FindByEmailAsync(email) != null)
            {
                errors.Add(new ServiceError(nameof(input.Email), "Register_Error_DuplicateEmail"));
            }

            if (errors.Count > 0)
            {
                return ServiceResult<AuthResponseDto>.Invalid(errors);
            }

            var user = new User
            {
                Email = email,
                PasswordHash = PasswordHasher.Hash(input.Password),
                Role = Roles.Utilisateur,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.UtcNow
            };
            input.ApplyTo(user);

            try
            {
                await _users.AddAsync(user);
            }
            catch (DuplicateKeyException)
            {
                return ServiceResult<AuthResponseDto>.Invalid(nameof(input.Email), "Register_Error_DuplicateEmail");
            }

            await _credits.GrantWelcomeCreditsAsync(user.Id!);

            return ServiceResult<AuthResponseDto>.Ok(CreateResponse(user));
        }

        public async Task<LoginResult> LoginAsync(LoginInputDto input)
        {
            var now = DateTime.UtcNow;
            var user = await _users.FindByEmailAsync(input.Email);
            if (user == null || user.IsLockedOut(now))
            {
                return new LoginResult(LoginStatus.Failed);
            }

            if (LoginAttempts.IsBlocked(user, now))
            {
                return new LoginResult(LoginStatus.Blocked, BlockedUntil: user.LoginBlockedUntil);
            }

            if (!PasswordHasher.Verify(input.Password, user.PasswordHash))
            {
                return await LoginAttempts.RecordFailureAsync(_users, user, now);
            }

            await LoginAttempts.ResetAsync(_users, user);
            return await FinishLoginAsync(user, input.DeviceToken, now);
        }

        public async Task<LoginResult> LoginWithGoogleAsync(GoogleLoginInputDto input)
        {
            var now = DateTime.UtcNow;
            var identity = await _google.ValidateAsync(input.Credential);
            if (identity == null || !identity.EmailVerified)
            {
                return new LoginResult(LoginStatus.Failed);
            }

            var user = await _users.FindByEmailAsync(identity.Email);
            if (user == null)
            {
                user = await CreateGoogleAccountAsync(identity);
                if (user == null)
                {
                    return new LoginResult(LoginStatus.Failed);
                }
            }
            else
            {
                if (user.IsLockedOut(now) || (user.GoogleSubject != null && user.GoogleSubject != identity.Subject))
                {
                    return new LoginResult(LoginStatus.Failed);
                }

                if (user.GoogleSubject == null)
                {
                    user.GoogleSubject = identity.Subject;
                    await _users.UpdateAsync(user.Id!, user);
                }
            }

            return await FinishLoginAsync(user, input.DeviceToken, now);
        }

        private async Task<User?> CreateGoogleAccountAsync(GoogleIdentity identity)
        {
            var user = new User
            {
                Email = identity.Email,
                PasswordHash = "",
                GoogleSubject = identity.Subject,
                ProfileIncomplete = true,
                Role = Roles.Utilisateur,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                DateOfBirth = new DateOnly(2000, 1, 1),
                TimeZone = "America/Toronto",
                TargetSleepHours = 8m,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _users.AddAsync(user);
            }
            catch (DuplicateKeyException)
            {
                var existing = await _users.FindByEmailAsync(identity.Email);
                return existing?.GoogleSubject == identity.Subject ? existing : null;
            }

            await _credits.GrantWelcomeCreditsAsync(user.Id!);
            return user;
        }

        private async Task<LoginResult> FinishLoginAsync(User user, string? deviceToken, DateTime now)
        {
            var twoFactor = user.TwoFactor ?? new TwoFactorSettings();
            if (twoFactor.Enabled && !IsTrustedDevice(twoFactor, deviceToken, now))
            {
                var challenge = LoginAttempts.NewToken();
                twoFactor.ChallengeHash = LoginAttempts.Hash(challenge);
                twoFactor.ChallengeExpiresAt = now.AddMinutes(5);
                await _users.UpdateTwoFactorAsync(user.Id!, twoFactor);
                return new LoginResult(LoginStatus.TwoFactorRequired, new AuthResponseDto
                {
                    TwoFactorRequired = true,
                    TwoFactorToken = challenge,
                    User = new UserDto { Email = user.Email }
                });
            }

            return new LoginResult(LoginStatus.Ok, CreateResponse(user));
        }

        public async Task<ServiceResult<UserDto>> CompleteProfileAsync(string userId, CompleteProfileInputDto input)
        {
            var user = await _users.GetByIdAsync(userId);
            if (user == null)
            {
                return ServiceResult<UserDto>.NotFound();
            }

            var errors = ValidateProfile(input);
            if (errors.Count > 0)
            {
                return ServiceResult<UserDto>.Invalid(errors);
            }

            input.ApplyTo(user);
            user.ProfileIncomplete = false;
            await _users.UpdateAsync(userId, user);
            return ServiceResult<UserDto>.Ok(user.ToDto());
        }

        private static bool IsTrustedDevice(TwoFactorSettings settings, string? deviceToken, DateTime now) =>
            !string.IsNullOrEmpty(deviceToken)
            && settings.TrustedDevices.Any(device => device.ExpiresAt > now && LoginAttempts.SameHash(device.Hash, deviceToken));

        public async Task<UserDto?> GetProfileAsync(string userId)
        {
            return (await _users.GetByIdAsync(userId))?.ToDto();
        }

        public async Task<string?> GetRoleAsync(string userId, string securityStamp)
        {
            var user = await _users.GetByIdAsync(userId);
            var valid = user != null
                && !user.IsLockedOut(DateTime.UtcNow)
                && (user.SecurityStamp ?? "") == securityStamp;
            return valid ? user!.Role : null;
        }

        public async Task<bool> EnsureAdministratorAsync(string email, string password)
        {
            var existing = await _users.FindByEmailAsync(email);
            if (existing != null)
            {
                return existing.Role == Roles.Administrateur
                    || await _users.UpdateRoleAsync(existing.Id!, Roles.Administrateur);
            }

            var registered = await RegisterAsync(new RegisterInputDto
            {
                Email = email,
                Password = password,
                DateOfBirth = new DateOnly(1990, 1, 1),
                TimeZone = "America/Toronto",
                TargetSleepHours = 8m
            });
            return registered.Status == ServiceStatus.Ok
                && await _users.UpdateRoleAsync(registered.Value!.User.Id, Roles.Administrateur);
        }

        public async Task<ServiceResult<UserDto>> UpdateProfileAsync(string userId, ProfileInputDto input)
        {
            var user = await _users.GetByIdAsync(userId);
            if (user == null)
            {
                return ServiceResult<UserDto>.NotFound();
            }

            var errors = ValidateProfile(input);
            if (errors.Count > 0)
            {
                return ServiceResult<UserDto>.Invalid(errors);
            }

            var targetChanged = user.TargetSleepHours != input.TargetSleepHours!.Value;
            input.ApplyTo(user);
            await _users.UpdateAsync(userId, user);

            if (targetChanged)
            {
                var entries = await _sleepEntries.GetByUserAsync(userId);
                foreach (var date in entries.Select(entry => entry.Date).Distinct().Order())
                {
                    await _scoring.RecalculateAsync(userId, date);
                }
            }

            return ServiceResult<UserDto>.Ok(user.ToDto());
        }

        public async Task<ServiceResult<AuthResponseDto>> ChangePasswordAsync(string userId, ChangePasswordInputDto input)
        {
            var user = await _users.GetByIdAsync(userId);
            if (user == null)
            {
                return ServiceResult<AuthResponseDto>.NotFound();
            }

            if (!PasswordHasher.Verify(input.CurrentPassword, user.PasswordHash))
            {
                return ServiceResult<AuthResponseDto>.Invalid(nameof(input.CurrentPassword), "Profile_Password_Error_Current");
            }

            user.PasswordHash = PasswordHasher.Hash(input.NewPassword);
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            if (!await _users.UpdatePasswordAsync(userId, user.PasswordHash, user.SecurityStamp))
            {
                return ServiceResult<AuthResponseDto>.NotFound();
            }

            return ServiceResult<AuthResponseDto>.Ok(CreateResponse(user));
        }

        private AuthResponseDto CreateResponse(User user)
        {
            var token = _tokens.CreateToken(user);
            return new AuthResponseDto { Token = token.Token, ExpiresAt = token.ExpiresAt, User = user.ToDto() };
        }

        private static List<ServiceError> ValidateProfile(ProfileInputDto input)
        {
            var errors = new List<ServiceError>();

            if (input.DateOfBirth!.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                errors.Add(new ServiceError(nameof(input.DateOfBirth), "Account_DateOfBirth_Past"));
            }

            if (!TimeZoneInfo.TryFindSystemTimeZoneById(input.TimeZone.Trim(), out _))
            {
                errors.Add(new ServiceError(nameof(input.TimeZone), "Account_TimeZone_Invalid"));
            }

            return errors;
        }
    }
}
