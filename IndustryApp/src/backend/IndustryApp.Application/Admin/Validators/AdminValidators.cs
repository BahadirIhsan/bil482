using FluentValidation;
using IndustryApp.Application.Admin.Contracts;

namespace IndustryApp.Application.Admin.Validators;

/// <summary>Ret gerekçesi zorunludur ve ustaya olduğu gibi gösterilir (YA-01).</summary>
public sealed class RejectMechanicValidator : AbstractValidator<IRejectMechanicRequest>
{
    public RejectMechanicValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Ret gerekçesi zorunludur.")
            .MaximumLength(500).WithMessage("Ret gerekçesi en fazla 500 karakter olabilir.");
    }
}

/// <summary>Kategori kodu büyük harf, rakam ve alt çizgidir (ör. BODY_FRONT_BUMPER); veritabanı sınırlarıyla aynı uzunluklar.</summary>
public sealed class CreateCategoryValidator : AbstractValidator<ICreateCategoryRequest>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("Kategori kodu zorunludur.")
            .MaximumLength(50).WithMessage("Kategori kodu en fazla 50 karakter olabilir.")
            .Matches("^[A-Za-z0-9_]+$").WithMessage("Kategori kodu yalnızca harf, rakam ve alt çizgi içerebilir.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Kategori adı zorunludur.")
            .MaximumLength(100).WithMessage("Kategori adı en fazla 100 karakter olabilir.");
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo((short)0).WithMessage("Sıra negatif olamaz.");
        RuleFor(x => x.ParentId).GreaterThan(0).When(x => x.ParentId.HasValue).WithMessage("Üst kategori geçersiz.");
    }
}

public sealed class UpdateCategoryValidator : AbstractValidator<IUpdateCategoryRequest>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Kategori adı zorunludur.")
            .MaximumLength(100).WithMessage("Kategori adı en fazla 100 karakter olabilir.");
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo((short)0).WithMessage("Sıra negatif olamaz.");
    }
}
