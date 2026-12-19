using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

public class MemberService(IStudioRepository repository, StudioClock clock)
{
    public IReadOnlyList<MemberDto> GetMembers() => repository.GetMembers().Select(ToDto).ToArray();
    public MemberDto GetById(int id) => ToDto(FindMember(id));
    public MemberDto Create(MemberRequest request) => ToDto(repository.AddMember(ValidateName(request.Name)));

    public MemberDto Update(int id, MemberRequest request)
    {
        FindMember(id);
        repository.UpdateMemberName(id, ValidateName(request.Name));
        return GetById(id);
    }

    // Üye silme: kimlik (id) ile çalışır. Aynı adlı iki üyeden yalnızca seçilen kayıt silinir.
    // Kayıt yoksa 404 döner; silinen kayıt veritabanından kalktığı için sayfa yenilense de geri gelmez.
    public void DeleteMember(int id)
    {
        FindMember(id);
        repository.DeleteMember(id);
    }

    public MemberLessonsDto GetLessons(int id)
    {
        FindMember(id);
        var ids = repository.GetEnrollments(id).Select(x => x.LessonTypeId).ToHashSet();
        var lessons = repository.GetLessonTypes().Where(x => ids.Contains(x.Id))
            .Select(x => new LookupDto(x.Id, x.Name)).ToArray();
        return new MemberLessonsDto(id, lessons);
    }

    public MemberLessonsDto UpdateLessons(int id, MemberLessonsRequest request)
    {
        FindMember(id);
        var ids = request.LessonTypeIds ?? throw new ValidationException("lessonTypeIds dizisi zorunludur.");
        if (ids.Distinct().Count() != ids.Length)
            throw new ValidationException("Aynı ders türü birden fazla kez seçilemez.");
        var validIds = repository.GetLessonTypes().Select(x => x.Id).ToHashSet();
        if (ids.Any(x => !validIds.Contains(x))) throw new ValidationException("Seçilen ders türlerinden biri mevcut değil.");
        repository.ReplaceEnrollments(id, ids);
        return GetLessons(id);
    }

    public MonthlyFeeDto GetMonthlyFee(int id) => new(id, FindMember(id).MonthlyFee, "TRY");

    public MonthlyFeeDto UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        FindMember(id);
        repository.UpdateMonthlyFee(id, InputRules.Money(request.MonthlyFee, "Aylık aidat"));
        return GetMonthlyFee(id);
    }

    public MembershipDueDto GetDue(int id, string period)
    {
        var member = FindMember(id);
        InputRules.Period(period);
        var due = repository.GetDue(id, period);
        // Kayıt yoksa sadece önerilen tutar gösterilir; ödeme yapılmış sayılmaz.
        return new MembershipDueDto(id, period, due?.Amount ?? member.MonthlyFee,
            due?.IsPaid ?? false, due is not null, "TRY");
    }

    public MembershipDueDto UpdateDue(int id, string period, MembershipDueRequest request)
    {
        FindMember(id);
        InputRules.Period(period);
        var amount = InputRules.Money(request.Amount, "Dönem tutarı");
        if (request.IsPaid is null) throw new ValidationException("isPaid alanı zorunludur.");
        var existing = repository.GetDue(id, period);
        repository.SaveDue(new MembershipDue(id, period, amount, request.IsPaid.Value,
            DueService.ResolvePaidOn(existing, request.IsPaid.Value, clock.Today)));
        return GetDue(id, period);
    }

    private Member FindMember(int id) => repository.GetMember(id) ?? throw new KeyNotFoundException("Üye bulunamadı.");
    private static MemberDto ToDto(Member member) => new(member.Id, member.Name);
    private static string ValidateName(string? name) => InputRules.Name(name, "Üye adı");
}
