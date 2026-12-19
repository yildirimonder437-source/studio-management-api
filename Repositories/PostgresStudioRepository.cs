using Npgsql;
using NpgsqlTypes;
using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Supabase PostgreSQL repository'si. Aynı sözleşme ve modeller: Controller / Service / DTO katmanları değişmez.
// Tüm sorgular parametrelidir (@id gibi); kullanıcı girişi SQL metnine eklenmez (SQL injection önlenir).
public class PostgresStudioRepository(NpgsqlDataSource dataSource) : IStudioRepository
{
    public void CheckConnection()
    {
        // 03_proje_gelistirmeleri.sql çalıştırılmadıysa API açılışta anlaşılır hata verir.
        using var command = dataSource.CreateCommand("""
            SELECT id, name, capacity FROM studio.rooms LIMIT 0;
            SELECT id, name, hourly_fee FROM studio.trainers LIMIT 0;
            SELECT id, name FROM studio.lesson_types LIMIT 0;
            SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions LIMIT 0;
            SELECT id, name, monthly_fee FROM studio.members LIMIT 0;
            SELECT member_id, lesson_type_id FROM studio.enrollments LIMIT 0;
            SELECT member_id, period, amount, is_paid, paid_on FROM studio.membership_dues LIMIT 0;
            SELECT id, session_id, member_id, created_at FROM studio.session_bookings LIMIT 0;
            """);
        command.ExecuteNonQuery();
    }

    // ---- Salonlar --------------------------------------------------------------------
    public IReadOnlyList<Room> GetRooms() => Query("SELECT id, name, capacity FROM studio.rooms ORDER BY id", ReadRoom);
    public Room? GetRoom(int id) => Query("SELECT id, name, capacity FROM studio.rooms WHERE id = @id",
        ReadRoom, ("id", id)).SingleOrDefault();
    public Room AddRoom(string name, int capacity) => Query("""
        INSERT INTO studio.rooms (name, capacity) VALUES (@name, @capacity)
        RETURNING id, name, capacity
        """, ReadRoom, ("name", name), ("capacity", capacity)).Single();
    public void UpdateRoom(Room room) => Update("UPDATE studio.rooms SET name = @name, capacity = @capacity WHERE id = @id",
        ("name", room.Name), ("capacity", room.Capacity), ("id", room.Id));
    public void DeleteRoom(int id) => Update("DELETE FROM studio.rooms WHERE id = @id", ("id", id));
    public int MoveSessionsToRoom(int fromRoomId, int targetRoomId)
    {
        using var command = CreateCommand("UPDATE studio.sessions SET room_id = @target WHERE room_id = @from",
            new (string Name, object Value)[] { ("target", targetRoomId), ("from", fromRoomId) });
        return command.ExecuteNonQuery();
    }

    // ---- Eğitmenler ------------------------------------------------------------------
    public IReadOnlyList<Trainer> GetTrainers() => Query("SELECT id, name, hourly_fee FROM studio.trainers ORDER BY id", ReadTrainer);
    public Trainer? GetTrainer(int id) => Query("SELECT id, name, hourly_fee FROM studio.trainers WHERE id = @id",
        ReadTrainer, ("id", id)).SingleOrDefault();
    public Trainer AddTrainer(string name, decimal hourlyFee) => Query("""
        INSERT INTO studio.trainers (name, hourly_fee) VALUES (@name, @fee)
        RETURNING id, name, hourly_fee
        """, ReadTrainer, ("name", name), ("fee", hourlyFee)).Single();
    public void UpdateTrainer(Trainer trainer) => Update("UPDATE studio.trainers SET name = @name, hourly_fee = @fee WHERE id = @id",
        ("name", trainer.Name), ("fee", trainer.HourlyFee), ("id", trainer.Id));
    public void DeleteTrainer(int id) => Update("DELETE FROM studio.trainers WHERE id = @id", ("id", id));

    // ---- Ders türleri ----------------------------------------------------------------
    public IReadOnlyList<LessonType> GetLessonTypes() => Query("SELECT id, name FROM studio.lesson_types ORDER BY id", ReadLessonType);
    public LessonType? GetLessonType(int id) => Query("SELECT id, name FROM studio.lesson_types WHERE id = @id",
        ReadLessonType, ("id", id)).SingleOrDefault();
    public LessonType AddLessonType(string name) => Query("""
        INSERT INTO studio.lesson_types (name) VALUES (@name) RETURNING id, name
        """, ReadLessonType, ("name", name)).Single();
    public void UpdateLessonType(LessonType lessonType) => Update("UPDATE studio.lesson_types SET name = @name WHERE id = @id",
        ("name", lessonType.Name), ("id", lessonType.Id));
    public void DeleteLessonType(int id) => Update("DELETE FROM studio.lesson_types WHERE id = @id", ("id", id));
    public int CountEnrollmentsByLessonType(int lessonTypeId) => Scalar(
        "SELECT COUNT(*)::int FROM studio.enrollments WHERE lesson_type_id = @id", ("id", lessonTypeId));

    // ---- Oturumlar -------------------------------------------------------------------
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        var sql = "SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions WHERE true";
        var parameters = new List<(string, object)>();
        if (date.HasValue) { sql += " AND session_date = @date"; parameters.Add(("date", date.Value)); }
        if (roomId.HasValue) { sql += " AND room_id = @room"; parameters.Add(("room", roomId.Value)); }
        return Query(sql + " ORDER BY session_date, start_time, id", ReadSession, parameters.ToArray());
    }
    public Session? GetSession(int id) => Query("""
        SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id
        FROM studio.sessions WHERE id = @id
        """, ReadSession, ("id", id)).SingleOrDefault();
    public Session AddSession(Session session) => Query("""
        INSERT INTO studio.sessions (session_date, start_time, lesson_type_id, room_id, trainer_id)
        VALUES (@date, @time, @lesson, @room, @trainer)
        RETURNING id, session_date, start_time, lesson_type_id, room_id, trainer_id
        """, ReadSession, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId)).Single();
    public void UpdateSession(Session session) => Update("""
        UPDATE studio.sessions SET session_date = @date, start_time = @time,
        lesson_type_id = @lesson, room_id = @room, trainer_id = @trainer WHERE id = @id
        """, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId), ("id", session.Id));

    public void DeleteSession(int id)
    {
        // Transaction: önce oturumun üye kayıtları, sonra oturum silinir. Biri başarısız olursa hiçbiri silinmez.
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "DELETE FROM studio.session_bookings WHERE session_id = @id", ("id", id));
        if (Execute(connection, transaction, "DELETE FROM studio.sessions WHERE id = @id", ("id", id)) == 0)
            throw new KeyNotFoundException("Oturum bulunamadı.");
        transaction.Commit();
    }

    // ---- Üye–oturum kayıtları --------------------------------------------------------
    public IReadOnlyList<SessionBooking> GetBookingsBySession(int sessionId) => Query("""
        SELECT id, session_id, member_id, created_at FROM studio.session_bookings
        WHERE session_id = @id ORDER BY id
        """, ReadBooking, ("id", sessionId));
    public IReadOnlyList<SessionBooking> GetBookingsByMember(int memberId) => Query("""
        SELECT id, session_id, member_id, created_at FROM studio.session_bookings
        WHERE member_id = @id ORDER BY id
        """, ReadBooking, ("id", memberId));
    public IReadOnlyDictionary<int, int> GetBookingCounts() => Query(
        "SELECT session_id, COUNT(*)::int FROM studio.session_bookings GROUP BY session_id",
        row => (SessionId: row.GetInt32(0), Count: row.GetInt32(1))).ToDictionary(x => x.SessionId, x => x.Count);
    public SessionBooking? GetBooking(int id) => Query("""
        SELECT id, session_id, member_id, created_at FROM studio.session_bookings WHERE id = @id
        """, ReadBooking, ("id", id)).SingleOrDefault();
    public SessionBooking AddBooking(int sessionId, int memberId) => Query("""
        INSERT INTO studio.session_bookings (session_id, member_id) VALUES (@session, @member)
        RETURNING id, session_id, member_id, created_at
        """, ReadBooking, ("session", sessionId), ("member", memberId)).Single();
    // Yalnızca kayıt satırı silinir; üye ve oturum tablolarına dokunulmaz.
    public void DeleteBooking(int id) => Update("DELETE FROM studio.session_bookings WHERE id = @id", ("id", id));

    // ---- Üyeler ----------------------------------------------------------------------
    public IReadOnlyList<Member> GetMembers() => Query("SELECT id, name, monthly_fee FROM studio.members ORDER BY id", ReadMember);
    public Member? GetMember(int id) => Query("SELECT id, name, monthly_fee FROM studio.members WHERE id = @id",
        ReadMember, ("id", id)).SingleOrDefault();
    public Member AddMember(string name) => Query("""
        INSERT INTO studio.members (name, monthly_fee) VALUES (@name, 0)
        RETURNING id, name, monthly_fee
        """, ReadMember, ("name", name)).Single();
    public void UpdateMemberName(int id, string name) => Update("UPDATE studio.members SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void UpdateMonthlyFee(int id, decimal amount) => Update("UPDATE studio.members SET monthly_fee = @amount WHERE id = @id",
        ("amount", amount), ("id", id));

    public void DeleteMember(int id)
    {
        // WHERE id = @id: ad ile değil birincil anahtarla silinir. Aynı adlı diğer üye etkilenmez.
        // Bağlı kayıtlar (oturum kayıtları, ders türü kayıtları, aidatlar) aynı transaction'da temizlenir.
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "DELETE FROM studio.session_bookings WHERE member_id = @id", ("id", id));
        Execute(connection, transaction, "DELETE FROM studio.enrollments WHERE member_id = @id", ("id", id));
        Execute(connection, transaction, "DELETE FROM studio.membership_dues WHERE member_id = @id", ("id", id));
        if (Execute(connection, transaction, "DELETE FROM studio.members WHERE id = @id", ("id", id)) == 0)
            throw new KeyNotFoundException("Üye bulunamadı.");
        transaction.Commit();
    }

    public IReadOnlyList<Enrollment> GetEnrollments(int memberId) => Query("""
        SELECT member_id, lesson_type_id FROM studio.enrollments WHERE member_id = @id ORDER BY lesson_type_id
        """, row => new Enrollment(row.GetInt32(0), row.GetInt32(1)), ("id", memberId));

    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        // Aynı üyenin iki eşzamanlı değişikliği birbirinin derslerini karıştırmaz.
        using var memberLock = new NpgsqlCommand("SELECT id FROM studio.members WHERE id = @id FOR UPDATE", connection, transaction);
        memberLock.Parameters.AddWithValue("id", memberId);
        if (memberLock.ExecuteScalar() is null) throw new KeyNotFoundException("Üye bulunamadı.");
        using var delete = new NpgsqlCommand("DELETE FROM studio.enrollments WHERE member_id = @id", connection, transaction);
        delete.Parameters.AddWithValue("id", memberId);
        delete.ExecuteNonQuery();
        foreach (var lessonId in lessonTypeIds)
        {
            using var insert = new NpgsqlCommand("INSERT INTO studio.enrollments (member_id, lesson_type_id) VALUES (@member, @lesson)", connection, transaction);
            insert.Parameters.AddWithValue("member", memberId);
            insert.Parameters.AddWithValue("lesson", lessonId);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    // ---- Aidatlar --------------------------------------------------------------------
    public MembershipDue? GetDue(int memberId, string period) => Query("""
        SELECT member_id, period, amount, is_paid, paid_on FROM studio.membership_dues
        WHERE member_id = @id AND period = @period
        """, ReadDue, ("id", memberId), ("period", period)).SingleOrDefault();

    public IReadOnlyList<MembershipDue> GetDues(string? period = null, bool? isPaid = null)
    {
        var sql = "SELECT member_id, period, amount, is_paid, paid_on FROM studio.membership_dues WHERE true";
        var parameters = new List<(string, object)>();
        if (period is not null) { sql += " AND period = @period"; parameters.Add(("period", period)); }
        if (isPaid is not null) { sql += " AND is_paid = @paid"; parameters.Add(("paid", isPaid.Value)); }
        return Query(sql + " ORDER BY period DESC, member_id", ReadDue, parameters.ToArray());
    }

    public void SaveDue(MembershipDue due)
    {
        using var command = dataSource.CreateCommand("""
            INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_on)
            VALUES (@id, @period, @amount, @paid, @paidOn)
            ON CONFLICT (member_id, period) DO UPDATE
               SET amount = EXCLUDED.amount, is_paid = EXCLUDED.is_paid, paid_on = EXCLUDED.paid_on
            """);
        command.Parameters.AddWithValue("id", due.MemberId);
        command.Parameters.AddWithValue("period", due.Period);
        command.Parameters.AddWithValue("amount", due.Amount);
        command.Parameters.AddWithValue("paid", due.IsPaid);
        // Bekleyen aidatta ödeme tarihi NULL olarak yazılır.
        command.Parameters.Add(new NpgsqlParameter("paidOn", NpgsqlDbType.Date) { Value = due.PaidOn.HasValue ? (object)due.PaidOn.Value : DBNull.Value });
        command.ExecuteNonQuery();
    }

    public void DeleteDue(int memberId, string period) => Update(
        "DELETE FROM studio.membership_dues WHERE member_id = @id AND period = @period",
        ("id", memberId), ("period", period));

    // ---- Raporlar --------------------------------------------------------------------
    // Performans kararı: Toplamlar SQL'de SUM ... FILTER ile TEK sorguda hesaplanır.
    // Tüm aidat kayıtlarını API belleğine çekip C#'ta toplamak yerine veritabanı yalnızca 6 sayı döndürür;
    // paid_on ve bekleyen aidat indeksleri (03 migration) taramayı küçültür.
    public CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd) => Query("""
        SELECT
            COALESCE(SUM(amount) FILTER (WHERE is_paid AND paid_on BETWEEN @weekStart AND @weekEnd), 0),
            COUNT(*) FILTER (WHERE is_paid AND paid_on BETWEEN @weekStart AND @weekEnd)::int,
            COALESCE(SUM(amount) FILTER (WHERE is_paid AND paid_on BETWEEN @monthStart AND @monthEnd), 0),
            COUNT(*) FILTER (WHERE is_paid AND paid_on BETWEEN @monthStart AND @monthEnd)::int,
            COALESCE(SUM(amount) FILTER (WHERE NOT is_paid), 0),
            COUNT(*) FILTER (WHERE NOT is_paid)::int
        FROM studio.membership_dues
        """, row => new CollectionTotals(row.GetDecimal(0), row.GetInt32(1), row.GetDecimal(2), row.GetInt32(3),
            row.GetDecimal(4), row.GetInt32(5)),
        ("weekStart", weekStart), ("weekEnd", weekEnd), ("monthStart", monthStart), ("monthEnd", monthEnd)).Single();

    public IReadOnlyList<MonthlyAmount> GetCollectedByMonth(DateOnly from, DateOnly to) => Query("""
        SELECT to_char(paid_on, 'YYYY-MM'), SUM(amount), COUNT(*)::int
        FROM studio.membership_dues
        WHERE is_paid AND paid_on BETWEEN @from AND @to
        GROUP BY 1 ORDER BY 1
        """, ReadMonthlyAmount, ("from", from), ("to", to));

    public IReadOnlyList<MonthlyAmount> GetPendingByPeriod(string fromPeriod, string toPeriod) => Query("""
        SELECT period, SUM(amount), COUNT(*)::int
        FROM studio.membership_dues
        WHERE NOT is_paid AND period BETWEEN @from AND @to
        GROUP BY period ORDER BY period
        """, ReadMonthlyAmount, ("from", fromPeriod), ("to", toPeriod));

    // ---- Ortak yardımcılar -----------------------------------------------------------
    private List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        using var reader = command.ExecuteReader();
        var results = new List<T>();
        while (reader.Read()) results.Add(map(reader));
        return results;
    }
    private void Update(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        if (command.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Kayıt bulunamadı.");
    }
    private int Scalar(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        return Convert.ToInt32(command.ExecuteScalar());
    }
    private static int Execute(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return command.ExecuteNonQuery();
    }
    private NpgsqlCommand CreateCommand(string sql, (string Name, object Value)[] parameters)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return command;
    }
    private static Room ReadRoom(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetInt32(2));
    private static Trainer ReadTrainer(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static LessonType ReadLessonType(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1));
    private static Member ReadMember(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Session ReadSession(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetFieldValue<DateOnly>(1),
        row.GetFieldValue<TimeOnly>(2), row.GetInt32(3), row.GetInt32(4), row.GetInt32(5));
    private static SessionBooking ReadBooking(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetInt32(1),
        row.GetInt32(2), row.GetDateTime(3));
    private static MembershipDue ReadDue(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1),
        row.GetDecimal(2), row.GetBoolean(3), row.IsDBNull(4) ? null : row.GetFieldValue<DateOnly>(4));
    private static MonthlyAmount ReadMonthlyAmount(NpgsqlDataReader row) => new(row.GetString(0), row.GetDecimal(1), row.GetInt32(2));
}
