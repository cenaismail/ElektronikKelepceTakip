namespace ElektronikKelepceTakip.Core.Enums
{
    public enum AlarmType
    {
        LowBattery,
        ZoneApproach,
        ZoneViolation,
        // Sorumluluk alanı sınırına yaklaştı
        BoundaryApproach,
        // Sorumluluk alanı dışına çıktı
        BoundaryExit,
        SignalLoss,
        // Kelepçe kesildi ya da çıkarıldı
        Tamper
    }
}
