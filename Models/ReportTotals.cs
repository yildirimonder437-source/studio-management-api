namespace StudioManagement.Models;

// Rapor sorgularının veritabanında hesaplanmış toplam sonuçları.
// Tüm aidat satırları API'ye taşınmaz; toplamlar tek SQL sorgusuyla gelir.
public record CollectionTotals(
    decimal WeeklyCollected,
    int WeeklyCount,
    decimal MonthlyCollected,
    int MonthlyCount,
    decimal PendingAmount,
    int PendingCount);

// Month: yyyy-MM. Amount: o aya ait toplam tutar. Count: kayıt sayısı.
public record MonthlyAmount(
    string Month,
    decimal Amount,
    int Count);
