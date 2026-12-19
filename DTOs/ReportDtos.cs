namespace StudioManagement.DTOs;

// Tahsilat (ödenmiş) ve bekleyen aidatlar AYRI alanlardadır; birbirine eklenmez.
// Örnek: biri ödenmiş, biri bekleyen iki adet 1.000 TL aidat → WeeklyCollected = 1000, PendingAmount = 1000.
public record CollectionReportDto(
    DateOnly ReferenceDate,
    DateOnly WeekStart,
    DateOnly WeekEnd,
    decimal WeeklyCollected,
    int WeeklyPaidCount,
    string Month,
    decimal MonthlyCollected,
    int MonthlyPaidCount,
    decimal PendingAmount,
    int PendingCount,
    string Currency);

// Aylık döküm satırı: Collected = o ay alınan ödemeler, Pending = o döneme ait hâlâ ödenmemiş aidatlar.
public record MonthlyReportRowDto(
    string Month,
    decimal Collected,
    int CollectedCount,
    decimal Pending,
    int PendingCount);
