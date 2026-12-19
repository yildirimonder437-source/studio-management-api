using System.Globalization;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

// Bellek (Memory) modu: Supabase bağlantısı olmadan derste/testte aynı sözleşmeyle çalışır.
// Asıl kalıcı veri PostgresStudioRepository (Supabase) üzerindedir.
public class MockStudioRepository : IStudioRepository
{
    private readonly object gate = new();
    private readonly List<Room> rooms = [new(1, "Salon 1", 12), new(2, "Salon 2", 10), new(3, "Salon 3", 8)];
    private readonly List<Trainer> trainers = [new(1, "Ece", 600), new(2, "Deniz", 550), new(3, "Ada", 650), new(4, "Can", 500)];
    private readonly List<LessonType> lessonTypes = [new(1, "Reformer"), new(2, "Mat Pilates"), new(3, "Yoga")];
    private readonly List<Member> members = Enumerable.Range(1, 12)
        .Select(id => new Member(id, $"Örnek Üye {id:00}", 1800)).ToList();
    private readonly List<Enrollment> enrollments = Enumerable.Range(1, 12)
        .Select(id => new Enrollment(id, (id - 1) % 3 + 1)).ToList();
    private readonly List<Session> sessions;
    private readonly List<MembershipDue> dues;
    private readonly List<SessionBooking> bookings;
    private int nextSessionId = 5;
    private int nextMemberId = 13;
    private int nextRoomId = 4;
    private int nextTrainerId = 5;
    private int nextLessonTypeId = 4;
    private int nextBookingId = 5;
    private readonly StudioClock clock;
    private readonly bool dailyDemoDates;
    private readonly DateOnly seedDate;

    public MockStudioRepository(StudioClock clock, bool dailyDemoDates = false)
    {
        this.clock = clock;
        this.dailyDemoDates = dailyDemoDates;
        var today = clock.Today;
        seedDate = today;
        sessions = [
            new(1, today, new TimeOnly(17, 0), 1, 1, 1),
            new(2, today, new TimeOnly(18, 0), 2, 2, 2),
            new(3, today.AddDays(1), new TimeOnly(10, 0), 3, 3, 3),
            new(4, today.AddDays(-1), new TimeOnly(16, 0), 1, 1, 4)
        ];
        var period = today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        dues = [new(1, period, 1800, true, today), new(2, period, 1800, false)];
        var now = DateTime.UtcNow;
        bookings = [new(1, 1, 1, now), new(2, 1, 4, now), new(3, 2, 2, now), new(4, 2, 5, now)];
    }

    // ---- Salonlar --------------------------------------------------------------------
    // Kopya listeler ve değiştirilemez record'lar, verinin dışarıdan değiştirilmesini önler.
    public IReadOnlyList<Room> GetRooms() { lock (gate) return rooms.ToArray(); }
    public Room? GetRoom(int id) { lock (gate) return rooms.Find(x => x.Id == id); }
    public Room AddRoom(string name, int capacity)
    {
        lock (gate)
        {
            var room = new Room(nextRoomId++, name, capacity);
            rooms.Add(room);
            return room;
        }
    }
    public void UpdateRoom(Room room) { lock (gate) rooms[IndexOf(rooms, x => x.Id == room.Id)] = room; }
    public void DeleteRoom(int id) { lock (gate) rooms.RemoveAt(IndexOf(rooms, x => x.Id == id)); }
    public int MoveSessionsToRoom(int fromRoomId, int targetRoomId)
    {
        lock (gate)
        {
            var moved = 0;
            for (var i = 0; i < sessions.Count; i++)
            {
                if (sessions[i].RoomId != fromRoomId) continue;
                sessions[i] = sessions[i] with { RoomId = targetRoomId };
                moved++;
            }
            return moved;
        }
    }

    // ---- Eğitmenler ------------------------------------------------------------------
    public IReadOnlyList<Trainer> GetTrainers() { lock (gate) return trainers.ToArray(); }
    public Trainer? GetTrainer(int id) { lock (gate) return trainers.Find(x => x.Id == id); }
    public Trainer AddTrainer(string name, decimal hourlyFee)
    {
        lock (gate)
        {
            var trainer = new Trainer(nextTrainerId++, name, hourlyFee);
            trainers.Add(trainer);
            return trainer;
        }
    }
    public void UpdateTrainer(Trainer trainer) { lock (gate) trainers[IndexOf(trainers, x => x.Id == trainer.Id)] = trainer; }
    public void DeleteTrainer(int id) { lock (gate) trainers.RemoveAt(IndexOf(trainers, x => x.Id == id)); }

    // ---- Ders türleri ----------------------------------------------------------------
    public IReadOnlyList<LessonType> GetLessonTypes() { lock (gate) return lessonTypes.ToArray(); }
    public LessonType? GetLessonType(int id) { lock (gate) return lessonTypes.Find(x => x.Id == id); }
    public LessonType AddLessonType(string name)
    {
        lock (gate)
        {
            var lessonType = new LessonType(nextLessonTypeId++, name);
            lessonTypes.Add(lessonType);
            return lessonType;
        }
    }
    public void UpdateLessonType(LessonType lessonType)
    {
        lock (gate) lessonTypes[IndexOf(lessonTypes, x => x.Id == lessonType.Id)] = lessonType;
    }
    public void DeleteLessonType(int id) { lock (gate) lessonTypes.RemoveAt(IndexOf(lessonTypes, x => x.Id == id)); }
    public int CountEnrollmentsByLessonType(int lessonTypeId)
    {
        lock (gate) return enrollments.Count(x => x.LessonTypeId == lessonTypeId);
    }

    // ---- Oturumlar -------------------------------------------------------------------
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        lock (gate) return sessions.Select(x => dailyDemoDates
            ? x with { Date = clock.Today.AddDays(x.Date.DayNumber - seedDate.DayNumber) } : x)
            .Where(x => (!date.HasValue || x.Date == date) &&
            (!roomId.HasValue || x.RoomId == roomId)).OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.Id).ToArray();
    }
    public Session? GetSession(int id) { lock (gate) return sessions.Find(x => x.Id == id); }
    public Session AddSession(Session session)
    {
        lock (gate)
        {
            var saved = session with { Id = nextSessionId++ };
            sessions.Add(saved);
            return saved;
        }
    }
    public void UpdateSession(Session session) { lock (gate) sessions[IndexOf(sessions, x => x.Id == session.Id)] = session; }
    public void DeleteSession(int id)
    {
        lock (gate)
        {
            var index = IndexOf(sessions, x => x.Id == id);
            bookings.RemoveAll(x => x.SessionId == id);
            sessions.RemoveAt(index);
        }
    }

    // ---- Üye–oturum kayıtları --------------------------------------------------------
    public IReadOnlyList<SessionBooking> GetBookingsBySession(int sessionId)
    {
        lock (gate) return bookings.Where(x => x.SessionId == sessionId).OrderBy(x => x.Id).ToArray();
    }
    public IReadOnlyList<SessionBooking> GetBookingsByMember(int memberId)
    {
        lock (gate) return bookings.Where(x => x.MemberId == memberId).OrderBy(x => x.Id).ToArray();
    }
    public IReadOnlyDictionary<int, int> GetBookingCounts()
    {
        lock (gate) return bookings.GroupBy(x => x.SessionId).ToDictionary(x => x.Key, x => x.Count());
    }
    public SessionBooking? GetBooking(int id) { lock (gate) return bookings.Find(x => x.Id == id); }
    public SessionBooking AddBooking(int sessionId, int memberId)
    {
        lock (gate)
        {
            var booking = new SessionBooking(nextBookingId++, sessionId, memberId, DateTime.UtcNow);
            bookings.Add(booking);
            return booking;
        }
    }
    public void DeleteBooking(int id) { lock (gate) bookings.RemoveAt(IndexOf(bookings, x => x.Id == id)); }

    // ---- Üyeler ----------------------------------------------------------------------
    public IReadOnlyList<Member> GetMembers() { lock (gate) return members.ToArray(); }
    public Member? GetMember(int id) { lock (gate) return members.Find(x => x.Id == id); }
    public Member AddMember(string name)
    {
        lock (gate)
        {
            var member = new Member(nextMemberId++, name, 0);
            members.Add(member);
            return member;
        }
    }
    public void UpdateMemberName(int id, string name)
    {
        lock (gate)
        {
            var index = IndexOf(members, x => x.Id == id);
            members[index] = members[index] with { Name = name };
        }
    }
    public void UpdateMonthlyFee(int id, decimal amount)
    {
        lock (gate)
        {
            var index = IndexOf(members, x => x.Id == id);
            members[index] = members[index] with { MonthlyFee = amount };
        }
    }
    public void DeleteMember(int id)
    {
        lock (gate)
        {
            // Kimlikle silinir: aynı ada sahip başka üyeler listede kalır.
            var index = IndexOf(members, x => x.Id == id);
            bookings.RemoveAll(x => x.MemberId == id);
            enrollments.RemoveAll(x => x.MemberId == id);
            dues.RemoveAll(x => x.MemberId == id);
            members.RemoveAt(index);
        }
    }
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId)
    {
        lock (gate) return enrollments.Where(x => x.MemberId == memberId).ToArray();
    }
    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        lock (gate)
        {
            enrollments.RemoveAll(x => x.MemberId == memberId);
            enrollments.AddRange(lessonTypeIds.Select(id => new Enrollment(memberId, id)));
        }
    }

    // ---- Aidatlar --------------------------------------------------------------------
    public MembershipDue? GetDue(int memberId, string period)
    {
        lock (gate) return dues.Find(x => x.MemberId == memberId && x.Period == period);
    }
    public IReadOnlyList<MembershipDue> GetDues(string? period = null, bool? isPaid = null)
    {
        lock (gate) return dues.Where(x => (period is null || x.Period == period) && (isPaid is null || x.IsPaid == isPaid))
            .OrderByDescending(x => x.Period).ThenBy(x => x.MemberId).ToArray();
    }
    public void SaveDue(MembershipDue due)
    {
        lock (gate)
        {
            dues.RemoveAll(x => x.MemberId == due.MemberId && x.Period == due.Period);
            dues.Add(due);
        }
    }
    public void DeleteDue(int memberId, string period)
    {
        lock (gate) dues.RemoveAt(IndexOf(dues, x => x.MemberId == memberId && x.Period == period));
    }

    // ---- Raporlar --------------------------------------------------------------------
    public CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd)
    {
        lock (gate)
        {
            var weekly = dues.Where(x => x.IsPaid && x.PaidOn >= weekStart && x.PaidOn <= weekEnd).ToArray();
            var monthly = dues.Where(x => x.IsPaid && x.PaidOn >= monthStart && x.PaidOn <= monthEnd).ToArray();
            var pending = dues.Where(x => !x.IsPaid).ToArray();
            return new CollectionTotals(weekly.Sum(x => x.Amount), weekly.Length,
                monthly.Sum(x => x.Amount), monthly.Length, pending.Sum(x => x.Amount), pending.Length);
        }
    }
    public IReadOnlyList<MonthlyAmount> GetCollectedByMonth(DateOnly from, DateOnly to)
    {
        lock (gate) return dues.Where(x => x.IsPaid && x.PaidOn >= from && x.PaidOn <= to)
            .GroupBy(x => x.PaidOn!.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .Select(g => new MonthlyAmount(g.Key, g.Sum(x => x.Amount), g.Count())).ToArray();
    }
    public IReadOnlyList<MonthlyAmount> GetPendingByPeriod(string fromPeriod, string toPeriod)
    {
        lock (gate) return dues.Where(x => !x.IsPaid && string.CompareOrdinal(x.Period, fromPeriod) >= 0
                && string.CompareOrdinal(x.Period, toPeriod) <= 0)
            .GroupBy(x => x.Period)
            .Select(g => new MonthlyAmount(g.Key, g.Sum(x => x.Amount), g.Count())).ToArray();
    }

    private static int IndexOf<T>(List<T> list, Predicate<T> match)
    {
        var index = list.FindIndex(match);
        if (index < 0) throw new KeyNotFoundException("Kayıt bulunamadı.");
        return index;
    }
}
