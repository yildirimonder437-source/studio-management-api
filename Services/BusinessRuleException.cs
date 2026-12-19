namespace StudioManagement.Services;

// İstek biçimce doğru ama bir iş kuralına takılıyorsa (ör. salona bağlı oturum varken salonu silmek)
// Service bu hatayı fırlatır; ApiExceptionFilter bunu HTTP 409 Conflict yanıtına çevirir.
public class BusinessRuleException(string message) : Exception(message);
