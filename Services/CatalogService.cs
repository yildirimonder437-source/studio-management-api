using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Salon, eğitmen ve ders türü tanımlarının iş kuralları.
// Controller yalnızca HTTP isteğini alır; "silinebilir mi?" gibi kararlar burada verilir.
public class CatalogService(IStudioRepository repository)
{
    // ================================= SALONLAR =================================
    public IReadOnlyList<RoomDto> GetRooms()
    {
        var sessions = repository.GetSessions();
        return repository.GetRooms()
            .Select(x => new RoomDto(x.Id, x.Name, x.Capacity, sessions.Count(s => s.RoomId == x.Id)))
            .ToArray();
    }

    public RoomDto GetRoomById(int id)
    {
        var room = FindRoom(id);
        return new RoomDto(room.Id, room.Name, room.Capacity, repository.GetSessions(roomId: id).Count);
    }

    public RoomDto CreateRoom(RoomRequest request)
    {
        var name = InputRules.Name(request.Name, "Salon adı");
        EnsureUniqueName(repository.GetRooms().Select(x => (x.Id, x.Name)), name, 0, "salon");
        var room = repository.AddRoom(name, ValidateCapacity(request.Capacity));
        return GetRoomById(room.Id);
    }

    public RoomDto UpdateRoom(int id, RoomRequest request)
    {
        var room = FindRoom(id);
        var name = InputRules.Name(request.Name, "Salon adı");
        EnsureUniqueName(repository.GetRooms().Select(x => (x.Id, x.Name)), name, id, "salon");
        var capacity = ValidateCapacity(request.Capacity);
        // Kapasite, bu salondaki herhangi bir oturumun mevcut kayıt sayısının altına düşürülemez.
        var counts = repository.GetBookingCounts();
        var maxBooked = repository.GetSessions(roomId: id).Select(s => counts.GetValueOrDefault(s.Id)).DefaultIfEmpty(0).Max();
        if (capacity < maxBooked)
            throw new BusinessRuleException($"Bu salondaki bir oturumda {maxBooked} kayıtlı üye var. Kapasite {maxBooked} değerinin altına düşürülemez.");
        repository.UpdateRoom(room with { Name = name, Capacity = capacity });
        return GetRoomById(id);
    }

    // Yazılım Mimarisi sorusu: "Salona bağlı oturum varsa silmeyi nerede engelliyorsunuz?" → BURADA.
    // Bağlı oturum varsa 409 Conflict döner ve kullanıcıdan önce oturumları taşıması istenir.
    // Veritabanındaki FOREIGN KEY (sessions.room_id → rooms.id) ikinci güvenlik katmanıdır.
    public void DeleteRoom(int id)
    {
        FindRoom(id);
        var sessionCount = repository.GetSessions(roomId: id).Count;
        if (sessionCount > 0)
            throw new BusinessRuleException(
                $"Bu salona bağlı {sessionCount} oturum var. Salonu silmeden önce oturumları başka bir salona taşıyın veya silin.");
        repository.DeleteRoom(id);
    }

    public MoveSessionsResultDto MoveRoomSessions(int id, MoveSessionsRequest request)
    {
        FindRoom(id);
        var targetId = request.TargetRoomId ?? throw new ValidationException("Hedef salon zorunludur.");
        if (targetId == id) throw new ValidationException("Hedef salon, taşınan salonla aynı olamaz.");
        var target = repository.GetRoom(targetId) ?? throw new ValidationException("Hedef salon mevcut değil.");

        // Taşıma sonrası aynı salonda aynı tarih ve saatte iki oturum oluşmamalı.
        var targetSlots = repository.GetSessions(roomId: targetId).Select(s => (s.Date, s.Time)).ToHashSet();
        var moving = repository.GetSessions(roomId: id);
        var clash = moving.FirstOrDefault(s => targetSlots.Contains((s.Date, s.Time)));
        if (clash is not null)
            throw new BusinessRuleException(
                $"{target.Name} salonunda {clash.Date:dd.MM.yyyy} {clash.Time:HH.mm} saatinde zaten oturum var. Önce o oturumu düzenleyin.");

        // Kapasite kontrolü: taşınan oturumların kayıt sayısı hedef salon kapasitesini aşmamalı.
        var counts = repository.GetBookingCounts();
        var overCapacity = moving.FirstOrDefault(s => counts.GetValueOrDefault(s.Id) > target.Capacity);
        if (overCapacity is not null)
            throw new BusinessRuleException(
                $"{overCapacity.Date:dd.MM.yyyy} tarihli oturumda {counts[overCapacity.Id]} kayıt var; {target.Name} kapasitesi {target.Capacity}.");

        var moved = repository.MoveSessionsToRoom(id, targetId);
        return new MoveSessionsResultDto(id, targetId, moved);
    }

    // ================================ EĞİTMENLER ================================
    public IReadOnlyList<TrainerDto> GetTrainers()
    {
        var sessions = repository.GetSessions();
        return repository.GetTrainers()
            .Select(x => new TrainerDto(x.Id, x.Name, x.HourlyFee, sessions.Count(s => s.TrainerId == x.Id)))
            .ToArray();
    }

    public TrainerDto CreateTrainer(TrainerRequest request)
    {
        var name = InputRules.Name(request.Name, "Eğitmen adı");
        var trainer = repository.AddTrainer(name, InputRules.Money(request.HourlyFee, "Saatlik ücret"));
        return new TrainerDto(trainer.Id, trainer.Name, trainer.HourlyFee, 0);
    }

    public TrainerDto UpdateTrainer(int id, TrainerRequest request)
    {
        var trainer = FindTrainer(id);
        var updated = trainer with
        {
            Name = InputRules.Name(request.Name, "Eğitmen adı"),
            HourlyFee = InputRules.Money(request.HourlyFee, "Saatlik ücret")
        };
        repository.UpdateTrainer(updated);
        return new TrainerDto(id, updated.Name, updated.HourlyFee, repository.GetSessions().Count(s => s.TrainerId == id));
    }

    public void DeleteTrainer(int id)
    {
        FindTrainer(id);
        var sessionCount = repository.GetSessions().Count(s => s.TrainerId == id);
        if (sessionCount > 0)
            throw new BusinessRuleException(
                $"Bu eğitmenin {sessionCount} oturumu var. Silmeden önce oturumları başka bir eğitmene atayın.");
        repository.DeleteTrainer(id);
    }

    public TrainerFeeDto GetTrainerFee(int id)
    {
        var trainer = FindTrainer(id);
        return new TrainerFeeDto(trainer.Id, trainer.HourlyFee, "TRY");
    }

    public TrainerFeeDto UpdateTrainerFee(int id, TrainerFeeRequest request)
    {
        var trainer = FindTrainer(id);
        var amount = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        repository.UpdateTrainer(trainer with { HourlyFee = amount });
        return GetTrainerFee(id);
    }

    // =============================== DERS TÜRLERİ ===============================
    public IReadOnlyList<LessonTypeDto> GetLessonTypes()
    {
        var sessions = repository.GetSessions();
        return repository.GetLessonTypes()
            .Select(x => new LessonTypeDto(x.Id, x.Name, sessions.Count(s => s.LessonTypeId == x.Id),
                repository.CountEnrollmentsByLessonType(x.Id)))
            .ToArray();
    }

    public LessonTypeDto CreateLessonType(LessonTypeRequest request)
    {
        var name = InputRules.Name(request.Name, "Ders türü adı");
        EnsureUniqueName(repository.GetLessonTypes().Select(x => (x.Id, x.Name)), name, 0, "ders türü");
        var lessonType = repository.AddLessonType(name);
        return new LessonTypeDto(lessonType.Id, lessonType.Name, 0, 0);
    }

    public LessonTypeDto UpdateLessonType(int id, LessonTypeRequest request)
    {
        var lessonType = FindLessonType(id);
        var name = InputRules.Name(request.Name, "Ders türü adı");
        EnsureUniqueName(repository.GetLessonTypes().Select(x => (x.Id, x.Name)), name, id, "ders türü");
        repository.UpdateLessonType(lessonType with { Name = name });
        return new LessonTypeDto(id, name, repository.GetSessions().Count(s => s.LessonTypeId == id),
            repository.CountEnrollmentsByLessonType(id));
    }

    public void DeleteLessonType(int id)
    {
        FindLessonType(id);
        var sessionCount = repository.GetSessions().Count(s => s.LessonTypeId == id);
        var enrollmentCount = repository.CountEnrollmentsByLessonType(id);
        if (sessionCount > 0 || enrollmentCount > 0)
            throw new BusinessRuleException(
                $"Bu ders türü {sessionCount} oturumda ve {enrollmentCount} üyenin ders kaydında kullanılıyor. Önce bu bağlantıları kaldırın.");
        repository.DeleteLessonType(id);
    }

    // ================================ YARDIMCILAR ===============================
    private Room FindRoom(int id) => repository.GetRoom(id) ?? throw new KeyNotFoundException("Salon bulunamadı.");
    private Trainer FindTrainer(int id) => repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
    private LessonType FindLessonType(int id) => repository.GetLessonType(id) ?? throw new KeyNotFoundException("Ders türü bulunamadı.");

    private static int ValidateCapacity(int? capacity)
    {
        if (capacity is null or < 1 or > 200)
            throw new ValidationException("Kapasite 1 ile 200 arasında olmalıdır.");
        return capacity.Value;
    }

    // Aynı isimde iki salon / ders türü listede karışıklık yaratır; büyük-küçük harf duyarsız kontrol edilir.
    private static void EnsureUniqueName(IEnumerable<(int Id, string Name)> items, string name, int currentId, string label)
    {
        if (items.Any(x => x.Id != currentId && string.Equals(x.Name.Trim(), name, StringComparison.CurrentCultureIgnoreCase)))
            throw new BusinessRuleException($"\"{name}\" adlı bir {label} zaten var. Farklı bir ad girin.");
    }
}
