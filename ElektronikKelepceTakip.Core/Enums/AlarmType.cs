namespace ElektronikKelepceTakip.Core.Enums
{
    public enum AlarmType
    {
        VictimApproach,
        VictimProximityViolation,
        // Mağdur panik butonuna bastı
        PanicButton,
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
