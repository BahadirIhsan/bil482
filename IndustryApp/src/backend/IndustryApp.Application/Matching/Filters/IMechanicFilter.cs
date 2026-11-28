namespace IndustryApp.Application.Matching.Filters;

/// <summary>
/// Filtre zincirinin bir halkası (PAT-03.3). Name, Matching:Filters listesindeki addır; zincirin sırası o listeden gelir.
/// </summary>
public interface IMechanicFilter
{
    string Name { get; }

    /// <summary>Sonraki halkayı bağlar ve onu döner; zincir akıcı biçimde kurulur.</summary>
    IMechanicFilter SetNext(IMechanicFilter? next);

    Task<IReadOnlyList<MechanicCandidate>> ApplyAsync(
        IMatchingContext context, IReadOnlyList<MechanicCandidate> candidates, CancellationToken ct);
}
