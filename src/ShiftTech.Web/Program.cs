using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OficinaDb>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("ShiftTech")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Relogio>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<ServicoDeAcesso>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/conta/entrar";
        o.AccessDeniedPath = "/conta/semacesso";
        o.ReturnUrlParameter = "voltar";
        o.ExpireTimeSpan = TimeSpan.FromHours(10);
        o.SlidingExpiration = true;
        o.Cookie.Name = "ShiftTech";
        o.Events.OnValidatePrincipal = ServicoDeAcesso.ValidarSessaoAsync;
    });

// Toda página exige login, a não ser que diga o contrário com [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Politicas.Atendimento, p => p.RequireRole(nameof(Perfil.Administrador), nameof(Perfil.Atendente)))
    .AddPolicy(Politicas.Administracao, p => p.RequireRole(nameof(Perfil.Administrador)))
    .AddPolicy(Politicas.Valores, p => p.RequireClaim(UsuarioExtensoes.PermissaoClaim, Politicas.Valores))
    .AddPolicy(Politicas.Precos, p => p.RequireClaim(UsuarioExtensoes.PermissaoClaim, Politicas.Precos))
    .AddPolicy(Politicas.Financeiro, p => p.RequireClaim(UsuarioExtensoes.PermissaoClaim, Politicas.Financeiro));

builder.Services.AddRouting(o => o.LowercaseUrls = true);
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
    o.ModelBinderProviders.Insert(0, new DecimalBrasileiro.Provedor());
    o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

    var mensagens = o.ModelBindingMessageProvider;
    mensagens.SetValueMustNotBeNullAccessor(_ => "Preencha este campo.");
    mensagens.SetAttemptedValueIsInvalidAccessor((valor, _) => $"\"{valor}\" não é um valor válido.");
    mensagens.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"\"{valor}\" não é um valor válido.");
    mensagens.SetValueIsInvalidAccessor(valor => $"\"{valor}\" não é um valor válido.");
    mensagens.SetValueMustBeANumberAccessor(_ => "Informe um número.");
});

var app = builder.Build();

var ptBr = CultureInfo.GetCultureInfo("pt-BR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new(ptBr),
    SupportedCultures = [ptBr],
    SupportedUICultures = [ptBr],
    RequestCultureProviders = []
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/erro/500");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/erro/{0}");

app.Use(async (contexto, proximo) =>
{
    var cabecalhos = contexto.Response.Headers;
    cabecalhos.XContentTypeOptions = "nosniff";
    cabecalhos["Referrer-Policy"] = "same-origin";
    cabecalhos.ContentSecurityPolicy =
        "default-src 'self'; style-src 'self' https://fonts.googleapis.com; font-src https://fonts.gstatic.com; " +
        "img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    await proximo();
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute("padrao", "{controller=Painel}/{action=Index}/{id?}").WithStaticAssets();

await PrepararBancoAsync(app);
app.Run();

static async Task PrepararBancoAsync(WebApplication app)
{
    await using var escopo = app.Services.CreateAsyncScope();
    var db = escopo.ServiceProvider.GetRequiredService<OficinaDb>();
    await db.Database.MigrateAsync();

    var hasher = escopo.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
    if (app.Configuration.GetValue<bool>("Demonstracao"))
    {
        await Demonstracao.CriarAsync(db, hasher, escopo.ServiceProvider.GetRequiredService<Relogio>());
        return;
    }

    if (await db.Usuarios.AnyAsync())
        return;

    // Primeira execução real: a conta inicial vem da configuração, nunca do código.
    var email = app.Configuration["Admin:Email"];
    var senha = app.Configuration["Admin:Senha"];
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
    {
        app.Logger.LogWarning("Nenhum usuário cadastrado. Defina Admin:Email e Admin:Senha para criar o administrador.");
        return;
    }
    var admin = new Usuario { Nome = "Administrador", Email = email.Trim().ToLowerInvariant(), Perfil = Perfil.Administrador };
    admin.SenhaHash = hasher.HashPassword(admin, senha);
    db.Usuarios.Add(admin);
    await db.SaveChangesAsync();
}

public partial class Program;
