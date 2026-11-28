using FluentValidation;
using IndustryApp.Application.Accounts.Contracts;

namespace IndustryApp.Application.Accounts.Validators;

/// <summary>Profil formlarının kuralları kayıt formlarıyla aynıdır (T-8.4); frontend Zod şemaları da aynı kuralları uygular.</summary>
public abstract class UpdateUserProfileRules<T> : AbstractValidator<T>
    where T : IUpdateUserProfileRequest
{
    protected UpdateUserProfileRules()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("Ad soyad zorunludur.")
            .MaximumLength(150).WithMessage("Ad soyad en fazla 150 karakter olabilir.");
        RuleFor(x => x.Phone).Matches(RegisterUserRules<IRegisterCustomerRequest>.PhonePattern)
            .WithMessage("Telefon 05XXXXXXXXX biçiminde olmalıdır.");
    }
}

public sealed class UpdateCustomerProfileValidator : UpdateUserProfileRules<IUpdateCustomerProfileRequest>
{
    public UpdateCustomerProfileValidator()
    {
        RuleFor(x => x.City).NotEmpty().WithMessage("İl zorunludur.").MaximumLength(50);
        RuleFor(x => x.District).MaximumLength(80);
    }
}

public sealed class UpdateMechanicProfileValidator : UpdateUserProfileRules<IUpdateMechanicProfileRequest>
{
    public const short MaxDailyCapacity = 50;

    public UpdateMechanicProfileValidator()
    {
        RuleFor(x => x.WorkshopName).NotEmpty().WithMessage("Atölye adı zorunludur.").MaximumLength(150);
        RuleFor(x => x.City).NotEmpty().WithMessage("İl zorunludur.").MaximumLength(50);
        RuleFor(x => x.District).NotEmpty().WithMessage("İlçe zorunludur.").MaximumLength(80);
        RuleFor(x => x.Address).NotEmpty().WithMessage("Adres zorunludur.").MaximumLength(300);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).WithMessage("Enlem -90 ile 90 arasında olmalıdır.");
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).WithMessage("Boylam -180 ile 180 arasında olmalıdır.");
        RuleFor(x => x.SpecialtyCategoryIds).NotEmpty().WithMessage("En az bir uzmanlık seçilmelidir.");
        RuleFor(x => x.DailyCapacity).InclusiveBetween((short)1, MaxDailyCapacity)
            .WithMessage($"Günlük kapasite 1 ile {MaxDailyCapacity} arasında olmalıdır.");
    }
}
