using System.Threading.RateLimiting;
using IndustryApp.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace IndustryApp.WebApi.Extensions;

/// <summary>"RateLimiting" bölümü. Limitler koda gömülmez (NFR-M2).</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int LoginPerMinute { get; init; } = 5;

    public int RegisterPerMinute { get; init; } = 3;

    /// <summary>Fotoğraf yükleme (endpoint 14), kullanıcı başına dakikalık sınır (SDD 12.2).</summary>
    public int UploadPerMinute { get; init; } = 30;
}

public static class RateLimitingExtensions
{
    public const string LoginPolicy = "login";
    public const string RegisterPolicy = "register";
    public const string UploadPolicy = "upload";

    /// <summary>
    /// Giriş ve kayıt için IP başına, fotoğraf yükleme için kullanıcı (sub) başına dakikalık sabit pencere (T-15).
    /// Aşımda 429 + TOO_MANY_REQUESTS. Caddy arkasında gerçek IP UseForwardedHeaders ile gelir (SecurityExtensions).
    /// </summary>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var limits = configuration.GetSection(RateLimitingOptions.SectionName).Get<RateLimitingOptions>() ?? new RateLimitingOptions();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(LoginPolicy, ctx => PerIp(ctx, limits.LoginPerMinute));
            options.AddPolicy(RegisterPolicy, ctx => PerIp(ctx, limits.RegisterPerMinute));
            options.AddPolicy(UploadPolicy, ctx => PerUser(ctx, limits.UploadPerMinute));
            options.OnRejected = async (ctx, ct) =>
            {
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Çok fazla deneme yapıldı. Lütfen biraz sonra tekrar deneyin."
                };
                problem.Extensions["code"] = ErrorCodes.TooManyRequests;
                problem.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
                await ctx.HttpContext.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json", ct);
            };
        });
        return services;
    }

    private static RateLimitPartition<string> PerUser(HttpContext ctx, int permitPerMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.User.FindFirst("sub")?.Value ?? ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? $"anon:{ctx.Connection.RemoteIpAddress}",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });

    private static RateLimitPartition<string> PerIp(HttpContext ctx, int permitPerMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
}
