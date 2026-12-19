using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Npgsql;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Service katmanından gelen hataları tek yerde uygun HTTP yanıtına çevirir (ProblemDetails JSON).
//   ValidationException      → 400 Bad Request   (geçersiz giriş: boş ad, hatalı tutar...)
//   KeyNotFoundException     → 404 Not Found     (kayıt yok)
//   BusinessRuleException    → 409 Conflict      (iş kuralı: salona bağlı oturum var, oturum dolu...)
//   PostgresException 23503  → 409 Conflict      (veritabanı yabancı anahtar koruması — ikinci güvenlik katmanı)
//   PostgresException 23505  → 409 Conflict      (aynı kayıt zaten var)
//   Diğer NpgsqlException    → 503               (veritabanına ulaşılamadı)
public class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var (status, title, detail) = context.Exception switch
        {
            ValidationException error => (400, "Giriş geçersiz.", error.Message),
            KeyNotFoundException error => (404, "Kayıt bulunamadı.", error.Message),
            BusinessRuleException error => (409, "İşlem iş kuralına takıldı.", error.Message),
            PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } =>
                (409, "Kayıt kullanımda.", "Bu kayda bağlı başka kayıtlar olduğu için işlem yapılamadı."),
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } =>
                (409, "Kayıt zaten var.", "Aynı bilgilerle bir kayıt zaten bulunuyor."),
            NpgsqlException => (503, "Veritabanı işlemi tamamlanamadı.", "Backend veritabanı bağlantısını ve şemasını kontrol edin."),
            _ => (0, "", "")
        };
        if (status == 0) return;
        context.Result = new ObjectResult(new ProblemDetails { Status = status, Title = title, Detail = detail })
        {
            StatusCode = status
        };
        context.ExceptionHandled = true;
    }
}
