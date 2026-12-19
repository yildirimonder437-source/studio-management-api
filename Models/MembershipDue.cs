namespace StudioManagement.Models;

// PaidOn: Ödemenin alındığı gün. Haftalık/aylık tahsilat raporu bu tarihe göre hesaplanır.
// Aidat "bekliyor" durumundaysa PaidOn boştur (null).
public record MembershipDue(
    int MemberId,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateOnly? PaidOn = null);
