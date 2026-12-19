using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

// Aidat takip listesindeki tek satır. PaidOn: ödeme günü (bekliyorsa null).
public record DueListItemDto(
    int MemberId,
    string MemberName,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateOnly? PaidOn,
    string Currency);

public class DueCreateRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir üye seçin.")]
    public int MemberId { get; set; }

    [Required(ErrorMessage = "Dönem zorunludur (yyyy-MM).")]
    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Dönem yyyy-MM biçiminde olmalıdır; örnek: 2026-12.")]
    public string Period { get; set; } = "";

    [Required(ErrorMessage = "Tutar zorunludur.")]
    // Not: Range sınırları tam sayı yazıldı; "0.01" Türkçe kültürde ondalık ayırıcı yüzünden okunamaz.
    // Tutarın 0'dan büyük olması DueService.CreateDue içinde ayrıca kontrol edilir.
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Tutar 0 ile 1000000 arasında olmalıdır.")]
    public decimal? Amount { get; set; }

    public bool IsPaid { get; set; }
}

public class DueStatusRequest
{
    [Required(ErrorMessage = "Ödeme durumu (isPaid) zorunludur.")]
    public bool? IsPaid { get; set; }
}
