namespace ElektronikKelepceTakip.Core.Enums
{
    public enum MonitoringStatus
    {
        // Birimimiz tarafından aktif olarak takip ediliyor
        Active,
        // Takip komşu birime devredildi
        Transferred,
        // Denetim süresi bitti
        Completed
    }
}
