using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CemacBourseCalc.Api.Erreurs;
using CemacBourseCalc.Api.Hebergement;
using CemacBourseCalc.Api.Securite;
using CemacBourseCalc.Application;
using CemacBourseCalc.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSecuriteAdmin();
builder.Services.AddHostedService<CemacBourseCalc.Api.Hebergement.ImportAutomatiqueBulletins>();
builder.Services.AddProxyInverse(builder.Configuration);

// Les énumérations circulent par leur nom (« Semestrielle », « Admin »), comme en base.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GestionnaireErreurs>();

// Limitation des requêtes : l'API est publique. Fenêtre fixe par adresse IP.
const string PolitiquePublique = "publique";
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(PolitiquePublique, contexte => RateLimitPartition.GetFixedWindowLimiter(
        contexte.Connection.RemoteIpAddress?.ToString() ?? "inconnue",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("LimiteRequetes:ParMinute", 60),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    // En plus : peu d'essais de connexion par minute et par IP, contre la recherche de mots de passe ;
    // et peu de signaux de présence par IP (un onglet en envoie un par minute), pour qu'on ne puisse
    // pas gonfler le compteur « en ligne » en inventant des identifiants.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexte =>
    {
        var ip = contexte.Connection.RemoteIpAddress?.ToString() ?? "inconnue";
        if (!HttpMethods.IsPost(contexte.Request.Method)) return RateLimitPartition.GetNoLimiter("libre");
        if (contexte.Request.Path.Equals($"{SecuriteAdmin.CheminAdmin}/session", StringComparison.OrdinalIgnoreCase))
            return ParMinute("connexion:" + ip, builder.Configuration.GetValue("LimiteRequetes:ConnexionsParMinute", 5));
        if (contexte.Request.Path.Equals("/api/presence", StringComparison.OrdinalIgnoreCase))
            return ParMinute("presence:" + ip, builder.Configuration.GetValue("LimiteRequetes:PresenceParMinute", 10));
        // Wouri : une personne qui lit les réponses ne pose pas plus de quelques questions par minute.
        if (contexte.Request.Path.Equals("/api/wouri/questions", StringComparison.OrdinalIgnoreCase))
            return ParMinute("wouri:" + ip, builder.Configuration.GetValue("LimiteRequetes:WouriParMinute", 6));
        return RateLimitPartition.GetNoLimiter("libre");
    });

    static RateLimitPartition<string> ParMinute(string cle, int limite) => RateLimitPartition.GetFixedWindowLimiter(
        cle, _ => new FixedWindowRateLimiterOptions { PermitLimit = limite, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
});

const string PolitiqueFront = "front";
builder.Services.AddCors(options => options.AddPolicy(PolitiqueFront, politique => politique
    .WithOrigins(builder.Configuration.GetSection("Front:Origines").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

// Création d'un compte (le premier en particulier) et mot de passe oublié, depuis le serveur : voir le README.
if (args is [CreationAdministrateurConsole.Commande, ..])
    return await CreationAdministrateurConsole.ExecuterAsync(app.Services);
if (args is [ReinitialisationMotDePasseConsole.Commande, ..])
    return await ReinitialisationMotDePasseConsole.ExecuterAsync(app.Services);

// En premier : seul le relais Cloudflare peut appeler l'API en ligne ; l'adresse du visiteur et le schéma
// (https) viennent ensuite des proxys de confiance, s'il y en a.
app.UseMiddleware<AccesParRelais>();
app.UseProxyInverse();
app.UseExceptionHandler();
app.UseMiddleware<EnTetesSecurite>();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
else app.UseHsts();

app.UseHttpsRedirection();
app.UseSiteFront();
app.UseCors(PolitiqueFront);
app.UseRateLimiter();
app.UseMiddleware<ProtectionCsrf>();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireRateLimiting(PolitiquePublique);
app.MapGet(AccesParRelais.CheminSante, () => Results.Text("ok")).ExcludeFromDescription();
app.MapSiteFront();

app.Run();
return 0;
