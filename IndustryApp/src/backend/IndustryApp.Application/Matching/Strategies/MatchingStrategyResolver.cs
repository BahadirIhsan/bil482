using IndustryApp.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace IndustryApp.Application.Matching.Strategies;

/// <summary>
/// Matching:Strategy ayarındaki koda göre stratejiyi seçer (PAT-03.2). Bilinmeyen kod uygulama açılışında
/// MatchingOptionsValidator tarafından reddedilir; yanlış ayar sessizce varsayılana düşmez.
/// </summary>
public interface IMatchingStrategyResolver
{
    IMatchingStrategy Resolve();
}

public sealed class MatchingStrategyResolver(IEnumerable<IMatchingStrategy> strategies, IOptions<MatchingOptions> options)
    : IMatchingStrategyResolver
{
    public IMatchingStrategy Resolve()
    {
        var code = options.Value.Strategy;
        return strategies.FirstOrDefault(s => string.Equals(s.Code, code, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"Matching:Strategy '{code}' tanımlı değil. Geçerli kodlar: {string.Join(", ", strategies.Select(s => s.Code))}.");
    }
}
