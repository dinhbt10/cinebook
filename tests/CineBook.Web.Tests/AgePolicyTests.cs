using CineBook.Application.Services;
using CineBook.Domain.Common;
using CineBook.Domain.Enums;
using Xunit;

namespace CineBook.Web.Tests;

public class AgePolicyTests
{
    [Theory]
    [InlineData("2010-06-15", "2026-06-14", 15)] // trước sinh nhật một ngày
    [InlineData("2010-06-15", "2026-06-15", 16)] // đúng ngày sinh nhật là đủ tuổi
    [InlineData("2008-02-29", "2026-02-28", 17)] // sinh 29/02, năm không nhuận
    public void Age_counts_full_years(string birth, string on, int expected)
    {
        Assert.Equal(expected, AgePolicy.AgeOn(DateOnly.Parse(birth), DateOnly.Parse(on)));
    }

    [Theory]
    [InlineData(AgeRating.P, 5, true)]
    [InlineData(AgeRating.K, 8, true)]
    [InlineData(AgeRating.T13, 12, false)]
    [InlineData(AgeRating.T13, 13, true)]
    [InlineData(AgeRating.T16, 15, false)]
    [InlineData(AgeRating.T18, 17, false)]
    [InlineData(AgeRating.T18, 18, true)]
    public void Rating_threshold_is_enforced(AgeRating rating, int age, bool allowed)
    {
        Assert.Equal(allowed, AgePolicy.CanWatch(rating, age));
    }

    // Giờ UTC: 14:00 UTC = 21:00 giờ VN.
    private static readonly DateTime Starts2100Vn = new(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Child_cannot_book_show_ending_after_22h()
    {
        var tenYearsOld = new DateOnly(2016, 1, 1);
        var r = BookingService.CheckAudience(tenYearsOld, AgeRating.P, Starts2100Vn, Starts2100Vn.AddMinutes(90));
        Assert.Equal("AGE_CURFEW", r.ErrorCode);
    }

    [Fact]
    public void Child_can_book_show_ending_before_22h()
    {
        var tenYearsOld = new DateOnly(2016, 1, 1);
        var r = BookingService.CheckAudience(tenYearsOld, AgeRating.K, Starts2100Vn, Starts2100Vn.AddMinutes(55));
        Assert.True(r.Succeeded);
    }

    [Fact]
    public void Teen_blocked_from_T16_and_adult_allowed()
    {
        var fourteen = new DateOnly(2012, 1, 1);
        var adult = new DateOnly(1990, 1, 1);
        var starts = new DateTime(2026, 12, 20, 5, 0, 0, DateTimeKind.Utc);
        Assert.Equal("AGE_RESTRICTED",
            BookingService.CheckAudience(fourteen, AgeRating.T16, starts, starts.AddHours(2)).ErrorCode);
        Assert.True(BookingService.CheckAudience(adult, AgeRating.T18, starts, starts.AddHours(2)).Succeeded);
    }

    [Fact]
    public void Missing_birth_date_only_blocks_restricted_movies()
    {
        var starts = new DateTime(2026, 12, 20, 5, 0, 0, DateTimeKind.Utc);
        Assert.True(BookingService.CheckAudience(null, AgeRating.P, starts, starts.AddHours(2)).Succeeded);
        Assert.Equal("BIRTHDATE_REQUIRED",
            BookingService.CheckAudience(null, AgeRating.T13, starts, starts.AddHours(2)).ErrorCode);
    }
}
