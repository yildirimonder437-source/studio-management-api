using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Ders programı (oturumlar) ve üye–oturum kayıtlarının iş kuralları.
public class SessionService(IStudioRepository repository, StudioClock clock)
{
    public IReadOnlyList<TodaySessionDto> GetToday()
    {
        return MapSessions(repository.GetSessions(clock.Today))
            .Select(x => new TodaySessionDto(x.Id, x.Time, x.Lesson, x.Room, x.Trainer))
            .ToArray();
    }

    public IReadOnlyList<SessionDto> GetSessions(DateOnly? date, int? roomId)
    {
        if (roomId.HasValue && roomId <= 0)
            throw new ValidationException("Salon kimliği pozitif olmalıdır.");
        if (roomId.HasValue && repository.GetRoom(roomId.Value) is null)
            throw new KeyNotFoundException("Salon bulunamadı.");
        return MapSessions(repository.GetSessions(date, roomId));
    }

    public SessionDto GetById(int id) => MapSessions([FindSession(id)]).Single();

    public SessionDto Create(SessionRequest request)
    {
        var session = ValidateAndMap(0, request);
        return GetById(repository.AddSession(session).Id);
    }

    public SessionDto Update(int id, SessionRequest request)
    {
        FindSession(id);
        var session = ValidateAndMap(id, request);
        var booked = repository.GetBookingsBySession(id).Count;
        var room = repository.GetRoom(session.RoomId)!;
        if (booked > room.Capacity)
            throw new BusinessRuleException($"Oturumda {booked} kayıtlı üye var; {room.Name} kapasitesi {room.Capacity}. Daha büyük bir salon seçin.");
        repository.UpdateSession(session);
        return GetById(id);
    }

    // Oturum silinince yalnızca o oturuma ait üye kayıtları da silinir; üyeler, salon ve eğitmen korunur.
    public void Delete(int id)
    {
        FindSession(id);
        repository.DeleteSession(id);
    }

    // ============================ ÜYE–OTURUM KAYITLARI ============================
    public IReadOnlyList<BookingDto> GetSessionBookings(int sessionId)
    {
        FindSession(sessionId);
        return MapBookings(repository.GetBookingsBySession(sessionId));
    }

    public IReadOnlyList<BookingDto> GetMemberBookings(int memberId)
    {
        if (repository.GetMember(memberId) is null) throw new KeyNotFoundException("Üye bulunamadı.");
        return MapBookings(repository.GetBookingsByMember(memberId))
            .OrderBy(x => x.Date).ThenBy(x => x.Time).ToArray();
    }

    public BookingDto CreateBooking(BookingRequest request)
    {
        var session = repository.GetSession(request.SessionId) ?? throw new ValidationException("Seçilen oturum mevcut değil.");
        if (repository.GetMember(request.MemberId) is null) throw new ValidationException("Seçilen üye mevcut değil.");
        var existing = repository.GetBookingsBySession(session.Id);
        if (existing.Any(x => x.MemberId == request.MemberId))
            throw new BusinessRuleException("Bu üye bu oturuma zaten kayıtlı.");
        var room = repository.GetRoom(session.RoomId)!;
        if (existing.Count >= room.Capacity)
            throw new BusinessRuleException($"Oturum dolu ({existing.Count}/{room.Capacity}). Başka bir oturum seçin.");
        var booking = repository.AddBooking(session.Id, request.MemberId);
        return MapBookings([booking]).Single();
    }

    // Yanlış kaydı kaldırır: YALNIZCA session_bookings satırı silinir. Üye, oturum ve diğer kayıtlar korunur.
    public void DeleteBooking(int bookingId)
    {
        if (repository.GetBooking(bookingId) is null) throw new KeyNotFoundException("Oturum kaydı bulunamadı.");
        repository.DeleteBooking(bookingId);
    }

    // ================================== YARDIMCILAR ==================================
    private Session FindSession(int id) => repository.GetSession(id) ?? throw new KeyNotFoundException("Oturum bulunamadı.");

    private Session ValidateAndMap(int id, SessionRequest request)
    {
        if (request.Date is null || request.Date == DateOnly.MinValue)
            throw new ValidationException("Geçerli bir tarih girin (yyyy-MM-dd).");
        if (!TimeOnly.TryParseExact(request.Time, "HH.mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new ValidationException("Saat HH.mm biçiminde olmalıdır; örnek: 17.00.");
        if (repository.GetLessonType(request.LessonTypeId) is null)
            throw new ValidationException("Seçilen ders türü mevcut değil.");
        var room = repository.GetRoom(request.RoomId) ?? throw new ValidationException("Seçilen salon mevcut değil.");
        var trainer = repository.GetTrainer(request.TrainerId) ?? throw new ValidationException("Seçilen eğitmen mevcut değil.");

        // Çakışma kontrolü: aynı gün ve saatte aynı salon veya aynı eğitmen iki oturuma verilemez.
        var sameSlot = repository.GetSessions(request.Date.Value).Where(x => x.Id != id && x.Time == time).ToArray();
        if (sameSlot.Any(x => x.RoomId == request.RoomId))
            throw new BusinessRuleException($"{room.Name} için {request.Date:dd.MM.yyyy} {request.Time} saatinde zaten bir oturum var.");
        if (sameSlot.Any(x => x.TrainerId == request.TrainerId))
            throw new BusinessRuleException($"{trainer.Name} {request.Date:dd.MM.yyyy} {request.Time} saatinde başka bir oturumda.");
        return new Session(id, request.Date.Value, time, request.LessonTypeId, request.RoomId, request.TrainerId);
    }

    // Performans: ders türü, salon ve eğitmen listeleri bir kez okunur, sözlükten eşlenir (her satır için sorgu atılmaz).
    private IReadOnlyList<SessionDto> MapSessions(IEnumerable<Session> sessions)
    {
        var lessons = repository.GetLessonTypes().ToDictionary(x => x.Id);
        var rooms = repository.GetRooms().ToDictionary(x => x.Id);
        var trainers = repository.GetTrainers().ToDictionary(x => x.Id);
        var counts = repository.GetBookingCounts();
        return sessions.Select(session =>
        {
            var lesson = lessons[session.LessonTypeId];
            var room = rooms[session.RoomId];
            var trainer = trainers[session.TrainerId];
            return new SessionDto(session.Id, session.Date, session.Time.ToString("HH.mm", CultureInfo.InvariantCulture),
                lesson.Id, lesson.Name, room.Id, room.Name, trainer.Id, trainer.Name,
                room.Capacity, counts.GetValueOrDefault(session.Id));
        }).ToArray();
    }

    private IReadOnlyList<BookingDto> MapBookings(IEnumerable<SessionBooking> bookings)
    {
        var members = repository.GetMembers().ToDictionary(x => x.Id);
        var lessons = repository.GetLessonTypes().ToDictionary(x => x.Id);
        var rooms = repository.GetRooms().ToDictionary(x => x.Id);
        // Performans: oturumlar da bir kez okunur; her kayıt için ayrı GetSession sorgusu atılmaz (N+1 önlenir).
        var sessions = repository.GetSessions().ToDictionary(x => x.Id);
        return bookings.Select(booking =>
        {
            var session = sessions[booking.SessionId];
            return new BookingDto(booking.Id, booking.SessionId, booking.MemberId, members[booking.MemberId].Name,
                session.Date, session.Time.ToString("HH.mm", CultureInfo.InvariantCulture),
                lessons[session.LessonTypeId].Name, rooms[session.RoomId].Name, booking.CreatedAt);
        }).ToArray();
    }
}
