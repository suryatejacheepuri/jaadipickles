using System.Text.Json;
using FluentValidation;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Domain.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Application.Auth;

public interface IAuthService
{
    Task<Result<AuthSession>> RegisterAsync(RegisterRequest request, ClientContext client, CancellationToken cancellationToken);

    Task<Result<AuthSession>> LoginAsync(LoginRequest request, ClientContext client, CancellationToken cancellationToken);

    Task<Result<AuthSession>> RefreshAsync(string? refreshToken, ClientContext client, CancellationToken cancellationToken);

    Task LogoutAsync(string? refreshToken, ClientContext client, CancellationToken cancellationToken);

    Task<Result<UserProfile>> GetProfileAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result> VerifyEmailAsync(VerifyEmailRequest request, ClientContext client, CancellationToken cancellationToken);

    Task<Result> ResendEmailVerificationAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, ClientContext client, CancellationToken cancellationToken);

    Task<Result> ResetPasswordAsync(ResetPasswordRequest request, ClientContext client, CancellationToken cancellationToken);
}

internal sealed partial class AuthService(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    IAccessTokenIssuer accessTokenIssuer,
    ISecureTokenService secureTokens,
    IEmailSender emailSender,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<ForgotPasswordRequest> forgotPasswordValidator,
    IValidator<ResetPasswordRequest> resetPasswordValidator,
    IValidator<VerifyEmailRequest> verifyEmailValidator,
    IOptions<AuthOptions> options,
    TimeProvider timeProvider,
    ILogger<AuthService> logger) : IAuthService
{
    private const int MaxConcurrencyRetries = 3;

    private static readonly Error InvalidCredentials =
        new(AuthErrorCodes.InvalidCredentials, "The email or password you entered is incorrect.", ErrorType.Unauthorized);

    private static readonly Error InvalidRefreshToken =
        new(AuthErrorCodes.InvalidRefreshToken, "Your session has expired. Please sign in again.", ErrorType.Unauthorized);

    private static readonly Error InvalidOrExpiredToken =
        new(AuthErrorCodes.InvalidOrExpiredToken, "This link is invalid or has expired. Please request a new one.", ErrorType.Validation);

    private readonly AuthOptions _options = options.Value;

    public async Task<Result<AuthSession>> RegisterAsync(RegisterRequest request, ClientContext client, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(registerValidator, request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var email = request.Email.Trim();
        var normalizedEmail = User.NormalizeEmail(email);
        var mobile = MobileNumbers.NormalizeIndian(request.MobileNumber)!;

        var conflicts = await FindRegistrationConflictsAsync(normalizedEmail, mobile, cancellationToken);
        if (conflicts is not null)
        {
            return conflicts;
        }

        var now = timeProvider.GetUtcNow();
        var user = User.Register(request.FullName, email, mobile, passwordHasher.Hash(request.Password), now);
        db.Users.Add(user);

        var customerRole = await db.Roles.SingleAsync(r => r.Id == Roles.CustomerId, cancellationToken);
        user.AssignRole(customerRole, now);

        var verificationToken = AddSecurityToken(user, SecurityTokenPurpose.EmailVerification, _options.EmailVerificationTokenLifetime, now);
        var session = StartSession(user, [Roles.Customer], now, client);
        Audit(AuditActions.UserRegistered, user.Id, client, now);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
        {
            // Lost a race with a concurrent registration using the same email or mobile.
            LogRegistrationRace(logger, ex.ConstraintName);
            db.ResetTracking();
            return await FindRegistrationConflictsAsync(normalizedEmail, mobile, cancellationToken)
                ?? Error.Conflict(AuthErrorCodes.EmailTaken, "An account with this email already exists.", "email");
        }

        await SendEmailSafelyAsync(
            () => emailSender.SendEmailVerificationAsync(user.Email, user.FullName, BuildLink("/auth/verify-email", verificationToken), cancellationToken),
            user.Id);

        return session;
    }

    public async Task<Result<AuthSession>> LoginAsync(LoginRequest request, ClientContext client, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(loginValidator, request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var identifier = request.Email.Trim();
        if (identifier.Contains('@', StringComparison.Ordinal))
        {
            var normalizedEmail = User.NormalizeEmail(identifier);
            return await WithConcurrencyRetryAsync(() => LoginCoreAsync(request.Password, client, normalizedEmail, null, cancellationToken));
        }

        var mobile = MobileNumbers.NormalizeIndian(identifier)!;
        return await WithConcurrencyRetryAsync(() => LoginCoreAsync(request.Password, client, null, mobile, cancellationToken));
    }

    public async Task<Result<AuthSession>> RefreshAsync(string? refreshToken, ClientContext client, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) || refreshToken.Length > 256)
        {
            return InvalidRefreshToken;
        }

        var tokenHash = secureTokens.Hash(refreshToken);
        return await WithConcurrencyRetryAsync(() => RefreshCoreAsync(tokenHash, client, cancellationToken));
    }

    public async Task LogoutAsync(string? refreshToken, ClientContext client, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) || refreshToken.Length > 256)
        {
            return;
        }

        var tokenHash = secureTokens.Hash(refreshToken);
        var token = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
        if (token is null)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        await RevokeFamilyAsync(token.FamilyId, now, client.IpAddress, RefreshTokenRevocationReasons.Logout, cancellationToken);
        Audit(AuditActions.SignedOut, token.UserId, client, now);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A concurrent refresh rotated the token; the family will be revoked on its next use.
            db.ResetTracking();
        }
    }

    public async Task<Result<UserProfile>> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserProfile(
                u.Id,
                u.FullName,
                u.Email,
                u.MobileNumber,
                u.EmailConfirmed,
                u.Roles.Select(r => r.Role.Name).ToList()))
            .SingleOrDefaultAsync(cancellationToken);

        return profile is null
            ? new Error(AuthErrorCodes.UserNotFound, "Account not found.", ErrorType.NotFound)
            : profile;
    }

    public async Task<Result> VerifyEmailAsync(VerifyEmailRequest request, ClientContext client, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(verifyEmailValidator, request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var now = timeProvider.GetUtcNow();
        var token = await FindUsableSecurityTokenAsync(request.Token, SecurityTokenPurpose.EmailVerification, now, cancellationToken);
        if (token is null)
        {
            return InvalidOrExpiredToken;
        }

        token.Consume(now);
        token.User.ConfirmEmail(now);
        Audit(AuditActions.EmailVerified, token.UserId, client, now);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ResendEmailVerificationAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return new Error(AuthErrorCodes.UserNotFound, "Account not found.", ErrorType.NotFound);
        }

        if (user.EmailConfirmed)
        {
            return Result.Success();
        }

        var now = timeProvider.GetUtcNow();
        var token = AddSecurityToken(user, SecurityTokenPurpose.EmailVerification, _options.EmailVerificationTokenLifetime, now);
        await db.SaveChangesAsync(cancellationToken);
        await SendEmailSafelyAsync(
            () => emailSender.SendEmailVerificationAsync(user.Email, user.FullName, BuildLink("/auth/verify-email", token), cancellationToken),
            user.Id);
        return Result.Success();
    }

    public async Task<Result> ForgotPasswordAsync(ForgotPasswordRequest request, ClientContext client, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(forgotPasswordValidator, request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var normalizedEmail = User.NormalizeEmail(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        // Always succeed so the response never reveals whether an account exists.
        if (user is null || !user.CanSignIn)
        {
            return Result.Success();
        }

        var now = timeProvider.GetUtcNow();
        var token = AddSecurityToken(user, SecurityTokenPurpose.PasswordReset, _options.PasswordResetTokenLifetime, now);
        Audit(AuditActions.PasswordResetRequested, user.Id, client, now);
        await db.SaveChangesAsync(cancellationToken);
        await SendEmailSafelyAsync(
            () => emailSender.SendPasswordResetAsync(user.Email, user.FullName, BuildLink("/auth/reset-password", token), cancellationToken),
            user.Id);
        return Result.Success();
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request, ClientContext client, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(resetPasswordValidator, request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var now = timeProvider.GetUtcNow();
        var token = await FindUsableSecurityTokenAsync(request.Token, SecurityTokenPurpose.PasswordReset, now, cancellationToken);
        if (token is null || !token.User.CanSignIn)
        {
            return InvalidOrExpiredToken;
        }

        var user = token.User;
        user.ChangePasswordHash(passwordHasher.Hash(request.Password), now);

        // Possession of the reset link proves control of the mailbox.
        user.ConfirmEmail(now);

        var outstanding = await db.UserSecurityTokens
            .Where(t => t.UserId == user.Id && t.Purpose == SecurityTokenPurpose.PasswordReset && t.ConsumedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var t in outstanding.Where(t => t.IsUsable(now)))
        {
            t.Consume(now);
        }

        var activeSessions = await db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var session in activeSessions)
        {
            session.Revoke(now, client.IpAddress, RefreshTokenRevocationReasons.PasswordChanged);
        }

        Audit(AuditActions.PasswordReset, user.Id, client, now);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<Result<AuthSession>> LoginCoreAsync(
        string password,
        ClientContext client,
        string? normalizedEmail,
        string? mobileE164,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var query = db.Users.Include(u => u.Roles).ThenInclude(r => r.Role);
        var user = normalizedEmail is not null
            ? await query.SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken)
            : await query.SingleOrDefaultAsync(u => u.MobileNumber == mobileE164, cancellationToken);

        if (user is null)
        {
            passwordHasher.PerformDummyVerification(password);
            Audit(AuditActions.SignInFailed, null, client, now, new { reason = "unknown_account" });
            await db.SaveChangesAsync(cancellationToken);
            return InvalidCredentials;
        }

        if (user.IsLockedOut(now))
        {
            return LockedError(user.LockoutEndUtc!.Value, now);
        }

        var check = passwordHasher.Verify(user.PasswordHash, password);
        if (check == PasswordCheck.Failed)
        {
            await ApplySignInFailureDelayAsync(user.AccessFailedCount, cancellationToken);

            var recentLockouts = await db.AuditLogs.CountAsync(
                a => a.UserId == user.Id
                    && a.Action == AuditActions.AccountLockedOut
                    && a.OccurredAtUtc >= now.Subtract(_options.LockoutRollingWindow),
                cancellationToken);

            var suppressLockout = recentLockouts >= _options.MaxLockoutsPerRollingDay;
            var lockedNow = false;
            if (suppressLockout)
            {
                user.RecordFailedSignInWithoutLockout(now, _options.MaxFailedSignInAttempts);
                Audit(AuditActions.SignInFailed, user.Id, client, now, new { reason = "wrong_password", lockoutSuppressed = true });
            }
            else
            {
                lockedNow = user.RecordFailedSignIn(
                    now,
                    _options.MaxFailedSignInAttempts,
                    _options.LockoutDuration,
                    _options.MaxLockoutDuration);
                Audit(lockedNow ? AuditActions.AccountLockedOut : AuditActions.SignInFailed, user.Id, client, now, new { reason = "wrong_password" });
            }

            await db.SaveChangesAsync(cancellationToken);
            if (lockedNow)
            {
                LogAccountLocked(logger, user.Id);
                return LockedError(user.LockoutEndUtc!.Value, now);
            }

            return InvalidCredentials;
        }

        if (!user.CanSignIn)
        {
            return new Error(AuthErrorCodes.AccountDisabled, "This account has been disabled. Please contact support.", ErrorType.Forbidden);
        }

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.UpgradePasswordHash(passwordHasher.Hash(password));
        }

        user.RecordSuccessfulSignIn(now);
        var session = StartSession(user, user.Roles.Select(r => r.Role.Name).ToList(), now, client);
        Audit(AuditActions.SignInSucceeded, user.Id, client, now);
        await db.SaveChangesAsync(cancellationToken);
        return session;
    }

    private async Task<Result<AuthSession>> RefreshCoreAsync(string tokenHash, ClientContext client, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var token = await db.RefreshTokens
            .Include(t => t.User).ThenInclude(u => u.Roles).ThenInclude(r => r.Role)
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (token is null)
        {
            return InvalidRefreshToken;
        }

        var user = token.User;
        RefreshToken successor;

        if (token.IsRevoked)
        {
            if (!await IsBenignConcurrentRotationAsync(token, now, cancellationToken) || !user.CanSignIn)
            {
                // A revoked token was replayed: assume theft and terminate the whole session family.
                await RevokeFamilyAsync(token.FamilyId, now, client.IpAddress, RefreshTokenRevocationReasons.ReuseDetected, cancellationToken);
                Audit(AuditActions.RefreshTokenReuseDetected, user.Id, client, now, new { familyId = token.FamilyId });
                await db.SaveChangesAsync(cancellationToken);
                LogRefreshTokenReuse(logger, user.Id, token.FamilyId);
                return InvalidRefreshToken;
            }

            successor = token.IssueSiblingAfterConcurrentRotation(NewRefreshTokenHash(out var siblingRaw), now, _options.RefreshTokenLifetime, client.IpAddress, client.UserAgent);
            return await CompleteRefreshAsync(user, successor, siblingRaw, cancellationToken);
        }

        if (token.IsExpired(now) || !user.CanSignIn)
        {
            token.Revoke(now, client.IpAddress, RefreshTokenRevocationReasons.AdminRevoked);
            await db.SaveChangesAsync(cancellationToken);
            return InvalidRefreshToken;
        }

        successor = token.Rotate(NewRefreshTokenHash(out var raw), now, _options.RefreshTokenLifetime, client.IpAddress, client.UserAgent);
        return await CompleteRefreshAsync(user, successor, raw, cancellationToken);
    }

    private async Task<Result<AuthSession>> CompleteRefreshAsync(User user, RefreshToken successor, string rawToken, CancellationToken cancellationToken)
    {
        db.RefreshTokens.Add(successor);
        var roles = user.Roles.Select(r => r.Role.Name).ToList();
        var accessToken = accessTokenIssuer.Issue(user, roles);
        await db.SaveChangesAsync(cancellationToken);
        return new AuthSession(accessToken.Token, accessToken.ExpiresAtUtc, rawToken, successor.ExpiresAtUtc, ToProfile(user, roles));
    }

    private async Task<bool> IsBenignConcurrentRotationAsync(RefreshToken token, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (_options.RefreshTokenReuseGracePeriod <= TimeSpan.Zero
            || token.RevocationReason != RefreshTokenRevocationReasons.Rotated
            || token.RevokedAtUtc is not { } revokedAt
            || now - revokedAt > _options.RefreshTokenReuseGracePeriod
            || token.IsExpired(now))
        {
            return false;
        }

        // Only benign if the family is still alive (not already terminated by logout or reuse detection).
        return await db.RefreshTokens.AnyAsync(t => t.FamilyId == token.FamilyId && t.RevokedAtUtc == null, cancellationToken);
    }

    private async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, string? ipAddress, string reason, CancellationToken cancellationToken)
    {
        var family = await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var t in family)
        {
            t.Revoke(now, ipAddress, reason);
        }
    }

    private AuthSession StartSession(User user, IReadOnlyCollection<string> roles, DateTimeOffset now, ClientContext client)
    {
        var refreshToken = RefreshToken.Issue(
            user.Id,
            NewRefreshTokenHash(out var raw),
            now,
            _options.RefreshTokenLifetime,
            _options.RefreshTokenFamilyLifetime,
            client.IpAddress,
            client.UserAgent);
        db.RefreshTokens.Add(refreshToken);

        var accessToken = accessTokenIssuer.Issue(user, roles);
        return new AuthSession(accessToken.Token, accessToken.ExpiresAtUtc, raw, refreshToken.ExpiresAtUtc, ToProfile(user, roles));
    }

    private string NewRefreshTokenHash(out string rawToken)
    {
        rawToken = secureTokens.GenerateToken();
        return secureTokens.Hash(rawToken);
    }

    private string AddSecurityToken(User user, SecurityTokenPurpose purpose, TimeSpan lifetime, DateTimeOffset now)
    {
        var raw = secureTokens.GenerateToken();
        db.UserSecurityTokens.Add(UserSecurityToken.Create(user, purpose, secureTokens.Hash(raw), now, lifetime));
        return raw;
    }

    private async Task<UserSecurityToken?> FindUsableSecurityTokenAsync(string rawToken, SecurityTokenPurpose purpose, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var hash = secureTokens.Hash(rawToken);
        var token = await db.UserSecurityTokens
            .Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == purpose, cancellationToken);
        return token is not null && token.IsUsable(now) ? token : null;
    }

    private async Task<Error?> FindRegistrationConflictsAsync(string normalizedEmail, string mobile, CancellationToken cancellationToken)
    {
        var matches = await db.Users
            .AsNoTracking()
            .Where(u => u.NormalizedEmail == normalizedEmail || u.MobileNumber == mobile)
            .Select(u => new { u.NormalizedEmail, u.MobileNumber })
            .ToListAsync(cancellationToken);

        if (matches.Count == 0)
        {
            return null;
        }

        var fieldErrors = new Dictionary<string, string[]>();
        if (matches.Exists(m => m.NormalizedEmail == normalizedEmail))
        {
            fieldErrors["email"] = ["An account with this email already exists."];
        }

        if (matches.Exists(m => m.MobileNumber == mobile))
        {
            fieldErrors["mobileNumber"] = ["An account with this mobile number already exists."];
        }

        var code = fieldErrors.ContainsKey("email") ? AuthErrorCodes.EmailTaken : AuthErrorCodes.MobileTaken;
        return new Error(code, "An account with these details already exists.", ErrorType.Conflict, fieldErrors);
    }

    private async Task<Result<T>> WithConcurrencyRetryAsync<T>(Func<Task<Result<T>>> operation)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxConcurrencyRetries)
            {
                db.ResetTracking();
            }
        }
    }

    private static async Task<Error?> ValidateAsync<T>(IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return Error.Validation(errors);
    }

    private async Task ApplySignInFailureDelayAsync(int priorFailedCount, CancellationToken cancellationToken)
    {
        if (_options.MaxSignInFailureDelayMilliseconds <= 0)
        {
            return;
        }

        var exponent = Math.Min(Math.Max(priorFailedCount, 0), 10);
        var delayMs = Math.Min((int)(250 * Math.Pow(2, exponent)), _options.MaxSignInFailureDelayMilliseconds);
        if (delayMs > 0)
        {
            await Task.Delay(delayMs, cancellationToken);
        }
    }

    private static Error LockedError(DateTimeOffset lockoutEnd, DateTimeOffset now)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling((lockoutEnd - now).TotalMinutes));
        return new Error(
            AuthErrorCodes.AccountLocked,
            $"Too many failed sign-in attempts. Please try again in {minutes} minute{(minutes == 1 ? string.Empty : "s")} or reset your password.",
            ErrorType.Locked);
    }

    private static UserProfile ToProfile(User user, IReadOnlyCollection<string> roles) =>
        new(user.Id, user.FullName, user.Email, user.MobileNumber, user.EmailConfirmed, [.. roles]);

    private Uri BuildLink(string path, string token) =>
        new(_options.PublicAppUrl, $"{path}?token={Uri.EscapeDataString(token)}");

    private void Audit(string action, Guid? userId, ClientContext client, DateTimeOffset now, object? details = null) =>
        db.AuditLogs.Add(new AuditLog
        {
            Action = action,
            UserId = userId,
            EntityType = userId is null ? null : nameof(User),
            EntityId = userId?.ToString(),
            NewValuesJson = details is null ? null : JsonSerializer.Serialize(details),
            IpAddress = client.IpAddress,
            UserAgent = client.UserAgent is { Length: > 512 } ua ? ua[..512] : client.UserAgent,
            CorrelationId = client.CorrelationId,
            OccurredAtUtc = now,
        });

    private async Task SendEmailSafelyAsync(Func<Task> send, Guid userId)
    {
        try
        {
            await send();
        }
        catch (Exception ex)
        {
            // Email delivery failure must not fail the user's request; the user can ask for a resend.
            LogEmailFailure(logger, ex, userId);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Registration lost a uniqueness race on {Constraint}")]
    private static partial void LogRegistrationRace(ILogger logger, string? constraint);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Account {UserId} locked out after repeated failed sign-ins")]
    private static partial void LogAccountLocked(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Refresh token reuse detected for user {UserId}; family {FamilyId} revoked")]
    private static partial void LogRefreshTokenReuse(ILogger logger, Guid userId, Guid familyId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to send email to user {UserId}")]
    private static partial void LogEmailFailure(ILogger logger, Exception exception, Guid userId);
}
