using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

public record TodaySessionDto(
    int Id,
    string Time,
    string Lesson,
    string Room,
    string Trainer);

// Capacity ve BookedCount: oturumun doluluk bilgisini (örn. 3/12) arayüzde göstermek için eklendi.
public record SessionDto(
    int Id,
    DateOnly Date,
    string Time,
    int LessonTypeId,
    string Lesson,
    int RoomId,
    string Room,
    int TrainerId,
    string Trainer,
    int Capacity = 0,
    int BookedCount = 0);

// Üye–oturum kaydı yanıtı: hem oturum tarafında (katılımcılar) hem üye tarafında kullanılır.
public record BookingDto(
    int Id,
    int SessionId,
    int MemberId,
    string MemberName,
    DateOnly Date,
    string Time,
    string Lesson,
    string Room,
    DateTime CreatedAt);

public class SessionRequest
{
    [Required(ErrorMessage = "Tarih zorunludur (yyyy-MM-dd).")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Saat zorunludur (HH.mm).")]
    [RegularExpression(@"^([01]\d|2[0-3])\.[0-5]\d$", ErrorMessage = "Saat HH.mm biçiminde olmalıdır; örnek: 17.00.")]
    public string Time { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir ders türü kimliği girin.")]
    public int LessonTypeId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir salon kimliği girin.")]
    public int RoomId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir eğitmen kimliği girin.")]
    public int TrainerId { get; set; }
}

public class BookingRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir oturum kimliği girin.")]
    public int SessionId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir üye kimliği girin.")]
    public int MemberId { get; set; }
}
