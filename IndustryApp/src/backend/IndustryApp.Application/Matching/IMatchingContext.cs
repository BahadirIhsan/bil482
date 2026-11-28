namespace IndustryApp.Application.Matching;

/// <summary>
/// Bir raporun eşleştirme turu boyunca strateji ve filtrelerin paylaştığı bağlam (UC-03). Filtreler kaç adayı
/// elediğini Trace ile yazar; tur sonunda MatchingService bu kayıtları tek satırda loglar.
/// </summary>
public interface IMatchingContext
{
    Guid ReportId { get; }

    string City { get; }

    double Latitude { get; }

    double Longitude { get; }

    /// <summary>Raporun hasar kalemlerinin kök kategorileri (Composite'teki EffectiveRootId).</summary>
    IReadOnlyCollection<int> RootCategoryIds { get; }

    /// <summary>Turun başladığı an; filtreler sistem saatini okumaz (A-6).</summary>
    DateTimeOffset Now { get; }

    void Trace(string filterName, int before, int after);

    IReadOnlyList<MatchingTraceEntry> TraceEntries { get; }
}

/// <summary>Bir filtrenin girişteki ve çıkıştaki aday sayısı.</summary>
public sealed record MatchingTraceEntry(string Filter, int Before, int After)
{
    public int Removed => Before - After;
}

public sealed class MatchingContext(
    Guid reportId,
    string city,
    double latitude,
    double longitude,
    IReadOnlyCollection<int> rootCategoryIds,
    DateTimeOffset now) : IMatchingContext
{
    private readonly List<MatchingTraceEntry> _trace = new();

    public Guid ReportId { get; } = reportId;

    public string City { get; } = city;

    public double Latitude { get; } = latitude;

    public double Longitude { get; } = longitude;

    public IReadOnlyCollection<int> RootCategoryIds { get; } = rootCategoryIds;

    public DateTimeOffset Now { get; } = now;

    public IReadOnlyList<MatchingTraceEntry> TraceEntries => _trace;

    public void Trace(string filterName, int before, int after) => _trace.Add(new MatchingTraceEntry(filterName, before, after));
}
