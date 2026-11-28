namespace IndustryApp.Infrastructure.Logging;

/// <summary>Telefon maskesi (NFR-S6): ilk 2 ve son 2 hane görünür, arası sabit 6 yıldız: 05321234567 → 05******67.</summary>
public static class PhoneMask
{
    public static string Apply(string? phone) =>
        string.IsNullOrEmpty(phone) || phone.Length < 6 ? "***" : $"{phone[..2]}******{phone[^2..]}";
}
