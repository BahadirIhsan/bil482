using FluentValidation;
using IndustryApp.Application.Offers.Contracts;
using IndustryApp.Domain.Offers;

namespace IndustryApp.Application.Offers.Validators;

/// <summary>
/// Teklif isteğinin biçim kuralları (SDD 7.4). Güncelleme isteği de ISubmitOfferRequest olduğu için aynı kurallar
/// endpoint 24'te de çalışır. Toplamın sıfırdan büyük olması ayrıca Offer.Create içinde de korunur.
/// </summary>
public sealed class SubmitOfferValidator : AbstractValidator<ISubmitOfferRequest>
{
    public const int MaxPriceItems = 20;
    public const short MaxEstimatedDays = 365;
    public const decimal MaxItemAmount = 10_000_000m;

    public SubmitOfferValidator()
    {
        // Güncellemede rapor, teklifin kendisinden okunur; gövdede gönderilmesi gerekmez.
        RuleFor(x => x.ReportId).NotEmpty().When(x => x is not IUpdateOfferRequest).WithMessage("Rapor belirtilmelidir.");
        RuleFor(x => x.EstimatedDays).InclusiveBetween((short)1, MaxEstimatedDays)
            .WithMessage($"Tahmini süre 1 ile {MaxEstimatedDays} gün arasında olmalıdır.");
        RuleFor(x => x.Note).MaximumLength(1000).WithMessage("Not en fazla 1000 karakter olabilir.");

        RuleFor(x => x.PriceItems).NotEmpty().WithMessage("En az bir fiyat kalemi girilmelidir.");
        RuleFor(x => x.PriceItems!.Count).LessThanOrEqualTo(MaxPriceItems).When(x => x.PriceItems is not null)
            .OverridePropertyName(nameof(ISubmitOfferRequest.PriceItems))
            .WithMessage($"En fazla {MaxPriceItems} fiyat kalemi girilebilir.");
        RuleFor(x => x.PriceItems)
            .Must(items => items!.Count(i => i.ItemType == PriceItemType.Labor) == 1)
            .When(x => x.PriceItems is { Count: > 0 })
            .WithMessage("Teklifte tam olarak bir işçilik kalemi olmalıdır.");
        RuleFor(x => x.PriceItems)
            .Must(items => items!.Sum(i => i.Amount) > 0)
            .When(x => x.PriceItems is { Count: > 0 })
            .WithMessage("Teklif toplamı sıfırdan büyük olmalıdır.");

        RuleForEach(x => x.PriceItems).ChildRules(item =>
        {
            item.RuleFor(i => i.ItemType).IsInEnum().WithMessage("Fiyat kalemi türü geçersiz.");
            item.RuleFor(i => i.Amount).InclusiveBetween(0, MaxItemAmount)
                .WithMessage("Fiyat kalemi tutarı 0 ile 10.000.000 arasında olmalıdır.");
            item.RuleFor(i => i.Description).MaximumLength(200).WithMessage("Kalem açıklaması en fazla 200 karakter olabilir.");
        });
    }
}
