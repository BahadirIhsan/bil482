using FluentAssertions;
using IndustryApp.Application.Abstractions.Repositories;
using IndustryApp.Application.Admin;
using IndustryApp.Application.Admin.Contracts;
using IndustryApp.Application.Catalog;
using IndustryApp.Domain.Catalog;
using IndustryApp.Domain.Common;
using Microsoft.Extensions.Caching.Memory;
using NSubstitute;

namespace IndustryApp.UnitTests.Application.Admin;

/// <summary>
/// YA-01 · PAT-02.2 · Kategori yönetimi: ağaç en fazla 3 seviyedir, pasif üst kategoriye ekleme yapılamaz ve her
/// değişiklik katalog önbelleğini temizler (değişiklik sihirbazda hemen görünür).
/// </summary>
public sealed class CategoryAdminServiceTests : IDisposable
{
    private readonly ServiceTestContext _ctx = new();
    private readonly IDamageCategoryRepository _categories = Substitute.For<IDamageCategoryRepository>();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly CategoryAdminService _service;

    public CategoryAdminServiceTests()
    {
        _service = new CategoryAdminService(_categories, _ctx.UnitOfWork, _cache);
    }

    public void Dispose() => _cache.Dispose();

    // TC-02.2.2
    [Fact]
    public async Task CreateCategory_FourthLevel_ReturnsMaxDepth()
    {
        var root = DamageCategory.Create("BODY", "Kaporta", 1);
        var child = DamageCategory.Create("BODY_FENDER", "Çamurluk", 1, root);
        var leaf = DamageCategory.Create("BODY_FENDER_FRONT_LEFT", "Sol ön çamurluk", 1, child);
        _categories.GetAsync(42, Arg.Any<CancellationToken>()).Returns(leaf);

        var result = await _service.CreateAsync(new Create(42, "BODY_FENDER_FRONT_LEFT_X", "Dördüncü seviye", 1), CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.CategoryMaxDepth);
        leaf.SubCategories.Should().BeEmpty();
        await _categories.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task CreateCategory_UnderParent_AddsChildAndClearsCache()
    {
        var root = DamageCategory.Create("BODY", "Kaporta", 1);
        _categories.GetAsync(7, Arg.Any<CancellationToken>()).Returns(root);
        _cache.Set(CatalogCacheKeys.DamageTree, "önbellekteki eski ağaç");

        var result = await _service.CreateAsync(new Create(7, "body_roof", "  Tavan ", 3), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Code.Should().Be("BODY_ROOF");
        result.Value.Name.Should().Be("Tavan");
        result.Value.Level.Should().Be(2);
        await _categories.Received(1).AddAsync(Arg.Any<DamageCategory>(), Arg.Any<CancellationToken>());
        _cache.TryGetValue(CatalogCacheKeys.DamageTree, out _).Should().BeFalse();
    }

    [Fact]
    public async Task CreateCategory_UnderInactiveParent_ReturnsCategoryInactive()
    {
        var root = DamageCategory.Create("BODY", "Kaporta", 1);
        root.Deactivate();
        _categories.GetAsync(7, Arg.Any<CancellationToken>()).Returns(root);

        var result = await _service.CreateAsync(new Create(7, "BODY_ROOF", "Tavan", 1), CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.CategoryInactive);
    }

    [Fact]
    public async Task SetActive_False_DeactivatesAndClearsCache()
    {
        var category = DamageCategory.Create("GLASS", "Cam", 2);
        _categories.GetAsync(5, Arg.Any<CancellationToken>()).Returns(category);
        _cache.Set(CatalogCacheKeys.DamageTree, "önbellekteki eski ağaç");

        var result = await _service.SetActiveAsync(new SetActive(5, false), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        category.IsActive.Should().BeFalse();
        _cache.TryGetValue(CatalogCacheKeys.DamageTree, out _).Should().BeFalse();
        await _ctx.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_UnknownCategory_ReturnsNotFound()
    {
        var result = await _service.UpdateAsync(new Update(999, "Yeni ad", 1), CancellationToken.None);

        result.Error!.Code.Should().Be(ErrorCodes.CategoryNotFound);
    }

    private sealed record Create(int? ParentId, string Code, string Name, short SortOrder) : ICreateCategoryRequest;

    private sealed record Update(int CategoryId, string Name, short SortOrder) : IUpdateCategoryRequest;

    private sealed record SetActive(int CategoryId, bool IsActive) : ISetCategoryActiveRequest;
}
