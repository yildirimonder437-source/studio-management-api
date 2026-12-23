using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Raporlar: Haftalık ve aylık TAHSİLAT (ödenen aidatlar) ile BEKLEYEN aidatlar ayrı hesaplanır.
// Tahsilat ölçütü paid_on (paranın alındığı gün); hafta Pazartesi–Pazar, saat dilimi Europe/Istanbul.
public class ReportService(IStudioRepository repository, StudioClock clock)
{
    public CollectionReportDto GetCollectionReport(DateOnly? date)
    {
        var reference = ValidateDate(date ?? clock.Today);
        var weekStart = reference.AddDays(-(((int)reference.DayOfWeek + 6) % 7)); // Pazartesi
        var weekEnd = weekStart.AddDays(6);                                       // Pazar
        var monthStart = new DateOnly(reference.Year, reference.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        // Toplamlar repository'de (Postgres: tek SQL sorgusu) hesaplanır; satırlar belleğe alınmaz.
        var totals = repository.GetCollectionTotals(weekStart, weekEnd, monthStart, monthEnd);
        return new CollectionReportDto(reference, weekStart, weekEnd,
            totals.WeeklyCollected, totals.WeeklyCount,
            monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture), totals.MonthlyCollected, totals.MonthlyCount,
            totals.PendingAmount, totals.PendingCount, "TRY");
    }

    public IReadOnlyList<MonthlyReportRowDto> GetMonthlyReport(int months, DateOnly? date)
    {
        if (months is < 1 or > 24) throw new ValidationException("Ay sayısı 1 ile 24 arasında olmalıdır.");
        var reference = ValidateDate(date ?? clock.Today);
        var lastMonth = new DateOnly(reference.Year, reference.Month, 1);
        var firstMonth = lastMonth.AddMonths(-(months - 1));
        var collected = repository.GetCollectedByMonth(firstMonth, lastMonth.AddMonths(1).AddDays(-1))
            .ToDictionary(x => x.Month);
        var pending = repository.GetPendingByPeriod(Key(firstMonth), Key(lastMonth)).ToDictionary(x => x.Month);

        // Kaydı olmayan aylar da 0 TL olarak listelenir; grafik/tablo boşluksuz görünür.
        return Enumerable.Range(0, months).Select(i =>
        {
            var month = Key(firstMonth.AddMonths(i));
            var c = collected.GetValueOrDefault(month);
            var p = pending.GetValueOrDefault(month);
            return new MonthlyReportRowDto(month, c?.Amount ?? 0, c?.Count ?? 0, p?.Amount ?? 0, p?.Count ?? 0);
        }).ToArray();
    }

    // Hafta/ay sınırı hesabı takvimin uçlarında taşmasın diye tarih makul bir aralıkta kabul edilir (500 yerine 400).
    private static DateOnly ValidateDate(DateOnly date)
    {
        if (date.Year is < 2000 or > 2100) throw new ValidationException("Rapor tarihi 2000 ile 2100 yılları arasında olmalıdır.");
        return date;
    }

    private static string Key(DateOnly date) => date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
}
