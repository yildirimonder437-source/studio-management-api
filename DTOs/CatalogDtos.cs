using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

public record LookupDto(int Id, string Name);
public record TrainerFeeDto(int TrainerId, decimal HourlyFee, string Currency);

// Salon listesinde kapasite ve bağlı oturum sayısı da gösterilir; silme öncesi kullanıcı uyarılır.
public record RoomDto(int Id, string Name, int Capacity, int SessionCount);
public record TrainerDto(int Id, string Name, decimal HourlyFee, int SessionCount);
public record LessonTypeDto(int Id, string Name, int SessionCount, int EnrollmentCount);
public record MoveSessionsResultDto(int FromRoomId, int TargetRoomId, int MovedCount);

public class TrainerFeeRequest
{
    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}

public class RoomRequest
{
    [Required(ErrorMessage = "Salon adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Salon adı 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Kapasite zorunludur.")]
    [Range(1, 200, ErrorMessage = "Kapasite 1 ile 200 arasında olmalıdır.")]
    public int? Capacity { get; set; }
}

public class TrainerRequest
{
    [Required(ErrorMessage = "Eğitmen adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Eğitmen adı 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Saatlik ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret 0 ile 1000000 arasında olmalıdır.")]
    public decimal? HourlyFee { get; set; }
}

public class LessonTypeRequest
{
    [Required(ErrorMessage = "Ders türü adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ders türü adı 2-100 karakter olmalıdır.")]
    public string Name { get; set; } = "";
}

public class MoveSessionsRequest
{
    [Required(ErrorMessage = "Hedef salon zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hedef salon kimliği girin.")]
    public int? TargetRoomId { get; set; }
}
