using System.Security.Claims;
using CineBook.Domain.Common;
using CineBook.Domain.Enums;

namespace CineBook.Web.Common;

// Lớp mỏng cho View: đổi nhãn phim dạng chuỗi sang AgePolicy và trả lý do khoá nút đặt vé.
// Chỉ phục vụ hiển thị. Chặn thật nằm ở BookingService.CheckAudience (server).
public static class AgeGate
{
    public static AgeRating Parse(string rating) =>
        Enum.TryParse<AgeRating>(rating, out var r) ? r : AgeRating.P;

    public static int MinimumAge(string rating) => AgePolicy.MinimumAge(Parse(rating));

    // null = đặt được; khác null = lý do khoá suất chiếu này với người đang xem.
    public static string? BlockReason(ClaimsPrincipal user, string rating, DateTime startsAtUtc, DateTime endsAtUtc)
    {
        var startsLocal = Fmt.ToVn(startsAtUtc);
        var age = user.AgeOn(DateOnly.FromDateTime(startsLocal));
        if (age == null) return null;

        var parsed = Parse(rating);
        if (!AgePolicy.CanWatch(parsed, age.Value))
            return $"Từ đủ {AgePolicy.MinimumAge(parsed)} tuổi";
        if (!AgePolicy.EndsBeforeCurfew(age.Value, startsLocal, Fmt.ToVn(endsAtUtc)))
            return $"Kết thúc sau {AgePolicy.CurfewHour(age.Value)}h";
        return null;
    }
}
