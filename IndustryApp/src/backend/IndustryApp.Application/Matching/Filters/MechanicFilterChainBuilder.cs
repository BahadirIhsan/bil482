using IndustryApp.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace IndustryApp.Application.Matching.Filters;

/// <summary>
/// Zinciri Matching:Filters listesindeki sırayla kurar (PAT-03.3, K-03). Listede olmayan filtre çalışmaz; listedeki
/// bilinmeyen ad uygulama açılışında MatchingOptionsValidator tarafından reddedilir.
/// </summary>
public interface IMechanicFilterChainBuilder
{
    /// <summary>Zincirin ilk halkası; liste boşsa null (adaylar olduğu gibi geçer).</summary>
    IMechanicFilter? Build();
}

public sealed class MechanicFilterChainBuilder(IEnumerable<IMechanicFilter> filters, IOptions<MatchingOptions> options)
    : IMechanicFilterChainBuilder
{
    public IMechanicFilter? Build()
    {
        var byName = filters.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);
        var ordered = options.Value.Filters
            .Select(name => byName.TryGetValue(name, out var filter)
                ? filter
                : throw new InvalidOperationException($"Matching:Filters içindeki '{name}' filtresi tanımlı değil."))
            .ToList();

        for (var i = 0; i < ordered.Count; i++)
            ordered[i].SetNext(i + 1 < ordered.Count ? ordered[i + 1] : null);

        return ordered.FirstOrDefault();
    }
}
