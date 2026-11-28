using System.Collections.Concurrent;
using IndustryApp.Application.Abstractions;
using IndustryApp.Application.Accounts.Contracts;
using IndustryApp.Application.Common;

namespace IndustryApp.IntegrationTests.Infrastructure;

/// <summary>Testte isteği yapan kullanıcı; her DI kapsamında ayrı ayarlanır.</summary>
public sealed class TestCurrentUser : ICurrentUser
{
    public Guid UserId { get; set; }

    public bool IsAuthenticated => UserId != Guid.Empty;

    /// <summary>null ise her rol kabul edilir (UC-04 testleri); rol kontrolünü sınayan testler açıkça verir.</summary>
    public IReadOnlyCollection<string>? Roles { get; set; }

    public bool IsInRole(string role) => Roles is null || Roles.Contains(role);

    public string? IpAddress => "127.0.0.1";
}

/// <summary>
/// IIdentityService'in test sürümü: UC-04 testleri yalnızca GetContactAsync kullanır. Gerçek sürüm
/// (UserManager sarmalayıcı) kimlik altyapısıyla birlikte gelir.
/// </summary>
public sealed class TestIdentityService : IIdentityService
{
    private readonly ConcurrentDictionary<Guid, IUserContact> _contacts = new();

    public void Add(Guid userId, string fullName, string phone, string email) =>
        _contacts[userId] = new Contact(userId, fullName, phone, email);

    public Task<IUserContact?> GetContactAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(_contacts.GetValueOrDefault(userId));

    public Task<Result<Guid>> CreateUserAsync(ICreateIdentityUserRequest request, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<Result<IUserTokenClaims>> ValidateCredentialsAsync(ILoginRequest request, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<IUserTokenClaims?> GetClaimsAsync(Guid userId, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<Result> UpdateProfileAsync(Guid userId, string fullName, string phone, CancellationToken ct)
    {
        if (!_contacts.TryGetValue(userId, out var current))
            return Task.FromResult(Result.Failure(Errors.Auth.TokenExpired));
        _contacts[userId] = new Contact(userId, fullName, phone, current.Email);
        return Task.FromResult(Result.Success());
    }

    private sealed record Contact(Guid UserId, string FullName, string Phone, string Email) : IUserContact;
}
