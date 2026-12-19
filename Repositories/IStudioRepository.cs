using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Veri erişim sözleşmesi. Service katmanı yalnızca bu arayüzü bilir;
// verinin bellekte (Mock) mi Supabase PostgreSQL'de (Postgres) mi tutulduğunu bilmez.
public interface IStudioRepository
{
    // ---- Salonlar --------------------------------------------------------------------
    IReadOnlyList<Room> GetRooms();
    Room? GetRoom(int id);
    Room AddRoom(string name, int capacity);
    void UpdateRoom(Room room);
    void DeleteRoom(int id);
    /// <summary>Bir salondaki tüm oturumları başka salona taşır; taşınan oturum sayısını döndürür.</summary>
    int MoveSessionsToRoom(int fromRoomId, int targetRoomId);

    // ---- Eğitmenler ------------------------------------------------------------------
    IReadOnlyList<Trainer> GetTrainers();
    Trainer? GetTrainer(int id);
    Trainer AddTrainer(string name, decimal hourlyFee);
    void UpdateTrainer(Trainer trainer);
    void DeleteTrainer(int id);

    // ---- Ders türleri ----------------------------------------------------------------
    IReadOnlyList<LessonType> GetLessonTypes();
    LessonType? GetLessonType(int id);
    LessonType AddLessonType(string name);
    void UpdateLessonType(LessonType lessonType);
    void DeleteLessonType(int id);
    int CountEnrollmentsByLessonType(int lessonTypeId);

    // ---- Oturumlar -------------------------------------------------------------------
    IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null);
    Session? GetSession(int id);
    Session AddSession(Session session);
    void UpdateSession(Session session);
    /// <summary>Oturumu ve yalnızca o oturuma ait üye kayıtlarını tek işlemde siler.</summary>
    void DeleteSession(int id);

    // ---- Üye–oturum kayıtları --------------------------------------------------------
    IReadOnlyList<SessionBooking> GetBookingsBySession(int sessionId);
    IReadOnlyList<SessionBooking> GetBookingsByMember(int memberId);
    IReadOnlyDictionary<int, int> GetBookingCounts();
    SessionBooking? GetBooking(int id);
    SessionBooking AddBooking(int sessionId, int memberId);
    void DeleteBooking(int id);

    // ---- Üyeler ----------------------------------------------------------------------
    IReadOnlyList<Member> GetMembers();
    Member? GetMember(int id);
    Member AddMember(string name);
    void UpdateMemberName(int id, string name);
    void UpdateMonthlyFee(int id, decimal amount);
    /// <summary>Yalnızca verilen kimlikteki üyeyi (ve ona bağlı kayıtları) siler; aynı adlı başka üyeler etkilenmez.</summary>
    void DeleteMember(int id);
    IReadOnlyList<Enrollment> GetEnrollments(int memberId);
    void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds);

    // ---- Aidatlar --------------------------------------------------------------------
    MembershipDue? GetDue(int memberId, string period);
    IReadOnlyList<MembershipDue> GetDues(string? period = null, bool? isPaid = null);
    void SaveDue(MembershipDue due);
    void DeleteDue(int memberId, string period);

    // ---- Raporlar (toplamlar veri kaynağında hesaplanır) -----------------------------
    CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd);
    IReadOnlyList<MonthlyAmount> GetCollectedByMonth(DateOnly from, DateOnly to);
    IReadOnlyList<MonthlyAmount> GetPendingByPeriod(string fromPeriod, string toPeriod);
}
