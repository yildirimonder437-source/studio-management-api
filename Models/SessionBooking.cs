namespace StudioManagement.Models;

// Üye–oturum kaydı: Bir üyenin belirli bir tarihteki/saatteki oturuma katılım kaydıdır.
// Enrollment (üye–ders türü) kaydından farklıdır; silinince üye ve oturum korunur.
public record SessionBooking(
    int Id,
    int SessionId,
    int MemberId,
    DateTime CreatedAt);
