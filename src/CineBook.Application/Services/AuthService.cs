using CineBook.Application.Abstractions;
using CineBook.Application.Common;
using CineBook.Application.Dtos;
using CineBook.Domain.Common;
using CineBook.Domain.Entities;
using CineBook.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CineBook.Application.Services;

public class AuthService(
    IAppDbContext db,
    IPasswordHasher hasher,
    ITokenService tokens,
    IDateTimeProvider clock)
{
    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest req, CancellationToken ct = default)
    {
        var email = req.Email.Trim().ToLowerInvariant();

        if (req.Password.Length < 6)
            return Result<AuthResponse>.Fail("WEAK_PASSWORD", "Mật khẩu phải có ít nhất 6 ký tự.");

        if (!req.AcceptDataPolicy)
            return Result<AuthResponse>.Fail("CONSENT_REQUIRED",
                "Bạn cần đồng ý với chính sách xử lý dữ liệu cá nhân để tạo tài khoản.");

        var birth = ValidateBirthDate(req.BirthDate);
        if (!birth.Succeeded)
            return Result<AuthResponse>.Fail(birth.ErrorCode!, birth.Error!);

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            return Result<AuthResponse>.Fail("EMAIL_TAKEN", "Email này đã được đăng ký.");

        var user = new User
        {
            Email = email,
            PasswordHash = hasher.Hash(req.Password),
            FullName = req.FullName.Trim(),
            Phone = req.Phone?.Trim(),
            BirthDate = req.BirthDate,
            DataConsentAtUtc = clock.UtcNow,
            Role = UserRole.Customer,
            EmailVerified = true
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return Result<AuthResponse>.Ok(BuildResponse(user));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || !hasher.Verify(req.Password, user.PasswordHash))
            return Result<AuthResponse>.Fail("INVALID_CREDENTIALS", "Email hoặc mật khẩu không đúng.");

        if (!user.IsActive)
            return Result<AuthResponse>.Fail("ACCOUNT_LOCKED", "Tài khoản đã bị khóa.");

        return Result<AuthResponse>.Ok(BuildResponse(user));
    }

    public async Task<UserDto?> GetMeAsync(Guid userId, CancellationToken ct = default)
    {
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, ct);
        return u is null ? null : ToDto(u);
    }

    // Ngày sinh chỉ được khai một lần (giống các rạp lớn): đã có thì không cho tự sửa,
    // tránh việc trẻ em đổi tuổi để mua vé phim T16/T18. Muốn sửa phải liên hệ rạp.
    public async Task<Result<UserDto>> SetBirthDateAsync(Guid userId, DateOnly? birthDate, CancellationToken ct = default)
    {
        var valid = ValidateBirthDate(birthDate);
        if (!valid.Succeeded)
            return Result<UserDto>.Fail(valid.ErrorCode!, valid.Error!);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return Result<UserDto>.Fail("NOT_FOUND", "Không tìm thấy tài khoản.");
        if (user.BirthDate is not null)
            return Result<UserDto>.Fail("BIRTHDATE_LOCKED",
                "Ngày sinh đã được khai báo và không thể tự thay đổi. Vui lòng liên hệ rạp để được hỗ trợ.");

        user.BirthDate = birthDate;
        await db.SaveChangesAsync(ct);
        return Result<UserDto>.Ok(ToDto(user));
    }

    private Result ValidateBirthDate(DateOnly? birthDate)
    {
        if (birthDate is null)
            return Result.Fail("BIRTHDATE_REQUIRED", "Vui lòng nhập ngày sinh.");
        var today = DateOnly.FromDateTime(clock.UtcNow.AddHours(7));
        var age = AgePolicy.AgeOn(birthDate.Value, today);
        if (birthDate > today || age > AgePolicy.MaxAge)
            return Result.Fail("BIRTHDATE_INVALID", "Ngày sinh không hợp lệ.");
        if (age < AgePolicy.MinRegisterAge)
            return Result.Fail("TOO_YOUNG",
                $"Khách dưới {AgePolicy.MinRegisterAge} tuổi vui lòng nhờ cha mẹ đặt vé bằng tài khoản của cha mẹ.");
        return Result.Ok();
    }

    private AuthResponse BuildResponse(User user) =>
        new(tokens.CreateAccessToken(user), clock.UtcNow.AddHours(8), ToDto(user));

    private static UserDto ToDto(User u) =>
        new(u.Id, u.Email, u.FullName, u.Phone, u.Role.ToString(), u.CinemaId, u.BirthDate);
}
