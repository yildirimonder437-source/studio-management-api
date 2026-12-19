namespace StudioManagement.Models;

// Capacity: Bir oturuma aynı anda kaydolabilecek en fazla üye sayısı (03 migration ile eklendi).
public record Room(
    int Id,
    string Name,
    int Capacity);
