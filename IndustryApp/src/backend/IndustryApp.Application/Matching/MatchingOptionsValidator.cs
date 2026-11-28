using IndustryApp.Application.Common.Options;
using IndustryApp.Application.Matching.Filters;
using IndustryApp.Application.Matching.Strategies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace IndustryApp.Application.Matching;

/// <summary>
/// Matching ayarını açılışta doğrular (K-03): strateji kodu ve filtre adları DI'da kayıtlı sınıflarla karşılaştırılır.
/// Kod listesi koda gömülmez; yeni strateji veya filtre yalnızca DI kaydıyla geçerli sayılır.
/// </summary>
public sealed class MatchingOptionsValidator(IServiceScopeFactory scopes) : IValidateOptions<MatchingOptions>
{
    public ValidateOptionsResult Validate(string? name, MatchingOptions options)
    {
        using var scope = scopes.CreateScope();
        var strategyCodes = scope.ServiceProvider.GetServices<IMatchingStrategy>().Select(s => s.Code).ToList();
        var filterNames = scope.ServiceProvider.GetServices<IMechanicFilter>().Select(f => f.Name).ToList();

        var failures = new List<string>();
        if (!strategyCodes.Contains(options.Strategy, StringComparer.OrdinalIgnoreCase))
            failures.Add($"Matching:Strategy '{options.Strategy}' tanımlı değil. Geçerli kodlar: {string.Join(", ", strategyCodes)}.");

        var unknown = options.Filters.Where(f => !filterNames.Contains(f, StringComparer.OrdinalIgnoreCase)).ToList();
        if (unknown.Count > 0)
            failures.Add($"Matching:Filters bilinmeyen filtre içeriyor: {string.Join(", ", unknown)}. Geçerli adlar: {string.Join(", ", filterNames)}.");

        if (options.Filters.Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Filters.Length)
            failures.Add("Matching:Filters aynı filtreyi birden fazla içeremez.");

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
