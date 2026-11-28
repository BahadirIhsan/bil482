using IndustryApp.Application.Offers.Contracts;
using IndustryApp.Domain.Common;
using IndustryApp.Domain.Offers;
using IndustryApp.Domain.Offers.Pricing;

namespace IndustryApp.Application.Offers;

/// <summary>
/// İstekteki fiyat kalemlerinden Decorator zincirini kurar (PAT-03.4). Tek Labor kalemi çekirdek (BasePrice) olur;
/// diğer kalemler girildiği sırayla kendi türlerinin dekoratörüyle sarılır.
/// Toplam ve kalem kırılımı her zaman zincirin kendisinden okunur; servis toplamı elle hesaplamaz.
/// </summary>
public static class PriceChain
{
    public static IPriceComponent Build(IReadOnlyList<PriceItemInput> items)
    {
        var labor = items.FirstOrDefault(i => i.ItemType == PriceItemType.Labor)
            ?? throw new DomainException(ErrorCodes.OfferLaborRequired, "Teklifte işçilik kalemi zorunludur.");

        IPriceComponent price = new BasePrice(labor.Amount, labor.Description);
        foreach (var item in items.Where(i => !ReferenceEquals(i, labor)))
            price = Wrap(price, item);

        return price;
    }

    private static IPriceComponent Wrap(IPriceComponent inner, PriceItemInput item) => item.ItemType switch
    {
        PriceItemType.Parts => new PartsCost(inner, item.Amount, item.Description),
        PriceItemType.Paint => new PaintCost(inner, item.Amount, item.Description),
        PriceItemType.Warranty => new WarrantyCost(inner, item.Amount, item.Description),
        PriceItemType.Other => new OtherCost(inner, item.Amount, item.Description),
        // İşçilik zincirin çekirdeğidir ve tektir; ikinci Labor kalemini validator zaten reddeder.
        _ => throw new DomainException(ErrorCodes.ValidationFailed, "Geçersiz fiyat kalemi türü.")
    };
}
