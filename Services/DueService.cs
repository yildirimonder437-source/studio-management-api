using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Aidat takibi: tüm üyelerin aidatlarını listeleme, yeni aidat ekleme,
// ödendi/bekliyor durumunu değiştirme ve hatalı aidat kaydını silme.
public class DueService(IStudioRepository repository, StudioClock clock)
{
    public IReadOnlyList<DueListItemDto> GetDues(string? period, string? status)
    {
        if (!string.IsNullOrWhiteSpace(period)) InputRules.Period(period);
        bool? isPaid = status?.Trim().ToLowerInvariant() switch
        {
            null or "" or "all" => null,
            "paid" => true,
            "pending" => false,
            _ => throw new ValidationException("Durum yalnızca all, paid veya pending olabilir.")
        };
        var members = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        return repository.GetDues(string.IsNullOrWhiteSpace(period) ? null : period, isPaid)
            .Select(x => ToDto(x, members.GetValueOrDefault(x.MemberId, $"Üye #{x.MemberId}")))
            .ToArray();
    }

    public DueListItemDto CreateDue(DueCreateRequest request)
    {
        var member = repository.GetMember(request.MemberId) ?? throw new ValidationException("Seçilen üye mevcut değil.");
        InputRules.Period(request.Period);
        var amount = InputRules.Money(request.Amount, "Aidat tutarı");
        if (amount <= 0) throw new ValidationException("Aidat tutarı 0'dan büyük olmalıdır.");
        // Bir üyenin aynı döneme ait tek aidatı olur (veritabanında PRIMARY KEY (member_id, period)).
        if (repository.GetDue(member.Id, request.Period) is not null)
            throw new BusinessRuleException($"{member.Name} için {request.Period} dönemine ait aidat zaten var. Listeden durumunu güncelleyin.");
        var due = new MembershipDue(member.Id, request.Period, amount, request.IsPaid, request.IsPaid ? clock.Today : null);
        repository.SaveDue(due);
        return ToDto(due, member.Name);
    }

    public DueListItemDto UpdateStatus(int memberId, string period, DueStatusRequest request)
    {
        var member = repository.GetMember(memberId) ?? throw new KeyNotFoundException("Üye bulunamadı.");
        InputRules.Period(period);
        var due = repository.GetDue(memberId, period) ?? throw new KeyNotFoundException("Bu döneme ait aidat kaydı bulunamadı.");
        var isPaid = request.IsPaid ?? throw new ValidationException("isPaid alanı zorunludur.");
        var updated = due with { IsPaid = isPaid, PaidOn = ResolvePaidOn(due, isPaid, clock.Today) };
        repository.SaveDue(updated);
        return ToDto(updated, member.Name);
    }

    public void DeleteDue(int memberId, string period)
    {
        InputRules.Period(period);
        if (repository.GetDue(memberId, period) is null)
            throw new KeyNotFoundException("Bu döneme ait aidat kaydı bulunamadı.");
        repository.DeleteDue(memberId, period);
    }

    // Ödeme tarihi kuralı: bekliyor → ödendi olunca bugünün tarihi yazılır; zaten ödenmişse ilk tarih korunur;
    // ödendi → bekliyor olunca tarih silinir (tahsilattan düşer).
    public static DateOnly? ResolvePaidOn(MembershipDue? existing, bool isPaid, DateOnly today)
    {
        if (!isPaid) return null;
        return existing is { IsPaid: true, PaidOn: not null } ? existing.PaidOn : today;
    }

    private static DueListItemDto ToDto(MembershipDue due, string memberName) =>
        new(due.MemberId, memberName, due.Period, due.Amount, due.IsPaid, due.PaidOn, "TRY");
}
