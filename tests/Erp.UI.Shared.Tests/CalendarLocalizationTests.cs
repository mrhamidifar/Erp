using Erp.UI.Shared;

namespace Erp.UI.Shared.Tests;

public sealed class CalendarLocalizationTests
{
    [Fact]
    public void Persian_localizer_translates_calendar_navigation_and_falls_back()
    {
        var localizer = new ErpMudLocalizer();
        Assert.Equal("ماه بعد", localizer["MudBaseDatePicker_NextMonth"].Value);
        Assert.False(localizer["MudBaseDatePicker_NextMonth"].ResourceNotFound);
        Assert.Equal("ماه قبل", localizer["MudBaseDatePicker_PrevMonth", "آذر ۱۴۰۵"].Value);
        Assert.False(localizer["MudBaseDatePicker_PrevMonth"].ResourceNotFound);
        Assert.True(localizer["Unknown_Key"].ResourceNotFound);
    }
}
