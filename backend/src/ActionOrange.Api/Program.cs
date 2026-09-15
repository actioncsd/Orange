using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ActionOrange.Api.Adapters.Filters;
using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application;
using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Infrastructure;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using ActionOrange.Infrastructure.Adapters.Startup;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    {
        options.Filters.Add<AntiforgeryFilter>();
        options.Filters.Add<ValidacaoFilter>();
    })
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ITenantContext, HttpTenantContext>();
builder.Services.AddScoped<ISessaoAutenticada, CookieSessaoAutenticada>();
builder.Services.AddScoped<ValidadorDeSessao>();

builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

var secaoAutenticacao = builder.Configuration.GetSection(AutenticacaoOptions.Secao);
builder.Services.Configure<AutenticacaoOptions>(secaoAutenticacao);
var autenticacao = secaoAutenticacao.Get<AutenticacaoOptions>() ?? new AutenticacaoOptions();

// Fora de desenvolvimento os cookies só trafegam em HTTPS (atrás de proxy, o esquema vem do X-Forwarded-Proto).
// Em desenvolvimento seguem o esquema da requisição, para a API funcionar em http://localhost.
var politicaCookieSeguro = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

// Chaves no banco: sem isso, cada deploy ou nova instância invalidaria todos os cookies emitidos.
builder.Services.AddDataProtection()
    .SetApplicationName("ActionOrange")
    .PersistKeysToDbContext<AppDbContext>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = AutenticacaoOptions.NomeCookieSessao;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = politicaCookieSeguro;
        options.Cookie.SameSite = autenticacao.CookieSameSite;
        options.ExpireTimeSpan = TimeSpan.FromHours(autenticacao.DuracaoSessaoHoras);
        options.SlidingExpiration = true;

        options.Events = new CookieAuthenticationEvents
        {
            // É uma API: sem redirecionamento para páginas de login/acesso negado.
            OnRedirectToLogin = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            },
            OnValidatePrincipal = async contexto =>
            {
                var validador = contexto.HttpContext.RequestServices.GetRequiredService<ValidadorDeSessao>();

                if (contexto.Principal is null || !await validador.EhValidaAsync(contexto.Principal, contexto.HttpContext.RequestAborted))
                {
                    contexto.RejectPrincipal();
                    await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            },
        };
    });

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = AutenticacaoOptions.CabecalhoCsrf;
    options.Cookie.Name = AutenticacaoOptions.NomeCookieAntiforgery;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = politicaCookieSeguro;
    options.Cookie.SameSite = autenticacao.CookieSameSite;
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(PoliticasDeAcesso.RequerOrganizacao, policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(ClaimsOrange.OrganizacaoId));

    options.AddPolicy(PoliticasDeAcesso.AdminPlataforma, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(Papeis.AdminPlataforma));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (contexto, cancellationToken) => new ValueTask(contexto.HttpContext.Response.WriteAsJsonAsync(
        new { error = "Muitas tentativas. Aguarde um minuto e tente novamente." }, cancellationToken));

    options.AddPolicy(PoliticasDeAcesso.LimiteAutenticacao, contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = contexto.RequestServices.GetRequiredService<IOptions<AutenticacaoOptions>>().Value.TentativasPorMinuto,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
});

// Atrás do proxy do host (ex.: Render) o IP do cliente e o esquema HTTPS chegam por cabeçalho. Só a entrada mais
// à direita (acrescentada pelo proxy) é usada, então um X-Forwarded-For forjado pelo cliente não burla o limite por IP.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();

if (allowedOrigins is null || allowedOrigins.Length == 0)
    throw new InvalidOperationException("Configuração 'Cors:AllowedOrigins' não definida ou vazia.");

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        // Com credenciais (cookie) as origens precisam ser explícitas.
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders(AutenticacaoOptions.CabecalhoCsrf);
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (context.Database.IsRelational())
        await context.Database.MigrateAsync();
}

await AdminPlataformaSeeder.SeedAsync(app.Services);

app.UseForwardedHeaders();

app.UseCors("Frontend");

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
