using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace IndustryApp.WebApi.Extensions;

/// <summary>"ForwardedHeaders" bölümü: yalnızca bu ağlardan gelen X-Forwarded-* başlıklarına güvenilir (Caddy ağı).</summary>
public sealed class ForwardedHeadersSettings
{
    public const string SectionName = "ForwardedHeaders";

    /// <summary>CIDR listesi, ör. "172.16.0.0/12" (Docker köprü ağları). Boşsa yalnızca loopback'e güvenilir.</summary>
    public string[] KnownNetworks { get; init; } = [];
}

/// <summary>
/// Güvenlik sıkılaştırması (rehber 4.5, SDD 15.2): forwarded headers, CORS ve API güvenlik başlıkları. HSTS Caddy'dedir.
/// </summary>
public static class SecurityExtensions
{
    public const string CorsPolicy = "spa";

    public static IServiceCollection AddApiSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        // Caddy arkasında gerçek istemci IP'si: aksi halde herkes Caddy'nin IP'sinden gelmiş sayılır ve IP bazlı
        // giriş/kayıt sınırı tüm kullanıcıları birlikte keser.
        var forwarded = configuration.GetSection(ForwardedHeadersSettings.SectionName).Get<ForwardedHeadersSettings>() ?? new();
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.ForwardLimit = 1;
            foreach (var cidr in forwarded.KnownNetworks)
            {
                var parts = cidr.Split('/');
                if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out var prefix) || !int.TryParse(parts[1], out var length))
                    throw new InvalidOperationException($"ForwardedHeaders:KnownNetworks içindeki '{cidr}' geçerli bir CIDR değil.");
                o.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, length));
            }
        });

        // Üretimde SPA ve API aynı alan adında olduğu için liste yalnızca o alan adını içerir.
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(o => o.AddPolicy(CorsPolicy, p => p
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

        return services;
    }

    /// <summary>Her API yanıtına X-Content-Type-Options: nosniff ve Referrer-Policy: no-referrer eklenir.</summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.XContentTypeOptions = "nosniff";
                context.Response.Headers["Referrer-Policy"] = "no-referrer";
                return Task.CompletedTask;
            });
            return next(context);
        });
}
