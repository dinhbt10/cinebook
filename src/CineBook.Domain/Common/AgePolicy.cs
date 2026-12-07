using CineBook.Domain.Enums;

namespace CineBook.Domain.Common;

// Quy tắc phân loại phim theo Luật Điện ảnh 2022 (Điều 32) và Thông tư 05/2023/TT-BVHTTDL:
//   P   — phổ biến cho mọi lứa tuổi.
//   K   — dưới 13 tuổi được xem nhưng phải có cha mẹ / người giám hộ đi cùng.
//   T13 — từ đủ 13 tuổi trở lên.  T16 — từ đủ 16 tuổi.  T18 — từ đủ 18 tuổi.
// Ngoài ra, suất chiếu cho trẻ dưới 13 tuổi phải kết thúc trước 22 giờ,
// cho trẻ dưới 16 tuổi phải kết thúc trước 23 giờ.
public static class AgePolicy
{
    public const int ChildAge = 13;
    public const int TeenAge = 16;
    public const int ChildCurfewHour = 22;
    public const int TeenCurfewHour = 23;
    public const int MinRegisterAge = 6;
    public const int MaxAge = 120;

    public static int MinimumAge(AgeRating rating) => rating switch
    {
        AgeRating.T13 => 13,
        AgeRating.T16 => 16,
        AgeRating.T18 => 18,
        _ => 0
    };

    // Phim T13 trở lên bắt buộc biết ngày sinh mới cho đặt vé.
    public static bool NeedsBirthDate(AgeRating rating) => MinimumAge(rating) > 0;

    public static int AgeOn(DateOnly birthDate, DateOnly onDate)
    {
        var age = onDate.Year - birthDate.Year;
        if (birthDate > onDate.AddYears(-age))
            age--;
        return age;
    }

    public static bool CanWatch(AgeRating rating, int age) => age >= MinimumAge(rating);

    // Giờ tối đa (giờ Việt Nam) mà suất chiếu được phép kết thúc với khán giả ở tuổi này; null = không giới hạn.
    public static int? CurfewHour(int age) =>
        age < ChildAge ? ChildCurfewHour : age < TeenAge ? TeenCurfewHour : null;

    // endsAtLocal là giờ kết thúc suất chiếu theo giờ Việt Nam.
    public static bool EndsBeforeCurfew(int age, DateTime startsAtLocal, DateTime endsAtLocal)
    {
        var hour = CurfewHour(age);
        if (hour is null) return true;
        var curfew = startsAtLocal.Date.AddHours(hour.Value);
        return endsAtLocal <= curfew;
    }

    public static string Describe(AgeRating rating) => rating switch
    {
        AgeRating.P => "Phim được phổ biến đến người xem ở mọi độ tuổi.",
        AgeRating.K => "Phim dành cho khán giả dưới 13 tuổi khi xem cùng cha mẹ hoặc người giám hộ.",
        AgeRating.T13 => "Phim dành cho khán giả từ đủ 13 tuổi trở lên.",
        AgeRating.T16 => "Phim dành cho khán giả từ đủ 16 tuổi trở lên.",
        AgeRating.T18 => "Phim dành cho khán giả từ đủ 18 tuổi trở lên.",
        _ => ""
    };
}
