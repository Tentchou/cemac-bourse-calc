using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Annonces.Interfaces;
using CemacBourseCalc.Application.Apercus.Interfaces;
using CemacBourseCalc.Application.Assistant.Interfaces;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Fractionnements.Interfaces;
using CemacBourseCalc.Application.Marche.Interfaces;
using CemacBourseCalc.Application.Place.Interfaces;
using CemacBourseCalc.Application.Presence.Interfaces;
using CemacBourseCalc.Application.Referentiel.Interfaces;
using CemacBourseCalc.Application.Titres.Interfaces;
using CemacBourseCalc.Infrastructure.Annonces;
using CemacBourseCalc.Infrastructure.Apercus;
using CemacBourseCalc.Infrastructure.Assistant;
using CemacBourseCalc.Infrastructure.Bulletins;
using CemacBourseCalc.Infrastructure.Ecriture;
using CemacBourseCalc.Infrastructure.Lecture;
using CemacBourseCalc.Infrastructure.Marche;
using CemacBourseCalc.Infrastructure.Pdf;
using CemacBourseCalc.Infrastructure.Persistence;
using CemacBourseCalc.Infrastructure.Presence;
using CemacBourseCalc.Infrastructure.Securite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CemacBourseCalc.Infrastructure;

public static class DependencyInjection
{
    public const string NomChaineConnexion = "CemacBourseCalc";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var chaine = configuration.GetConnectionString(NomChaineConnexion);
        if (string.IsNullOrWhiteSpace(chaine))
            throw new InvalidOperationException(
                $"La chaîne de connexion « {NomChaineConnexion} » est absente. En développement : dotnet user-secrets set \"ConnectionStrings:{NomChaineConnexion}\" \"Host=…\"");

        // Une seule source de connexions (pool Npgsql), partagée par EF Core et Dapper.
        var source = new NpgsqlDataSourceBuilder(chaine).Build();
        services.AddSingleton(source);

        services.AddDbContext<CalcDbContext>(options => options
            .UseNpgsql(source)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUniteDeTravail, UniteDeTravail>();
        services.AddScoped<IJournalAdmin, JournalAdminEcriture>();
        services.AddSingleton<IHacheurMotDePasse, HacheurMotDePasse>();

        services.AddScoped<IAdministrateursEcriture, AdministrateursEcriture>();
        services.AddScoped<ISessionsLecture, SessionsLecture>();
        services.AddScoped<IEmetteursEcriture, EmetteursEcriture>();
        services.AddScoped<IEmetteursLecture, EmetteursLecture>();
        services.AddScoped<IJoursNonOuvresEcriture, JoursNonOuvresEcriture>();
        services.AddScoped<ISeancesEcriture, SeancesEcriture>();
        services.AddScoped<IResumeSeanceLecture, ResumeSeanceLecture>();
        services.AddScoped<IParametresEcriture, ParametresEcriture>();
        services.AddScoped<ITitresEcriture, TitresEcriture>();
        services.AddScoped<IFractionnementsEcriture, FractionnementsEcriture>();
        services.AddScoped<IFractionnementsLecture, FractionnementsLecture>();
        services.AddScoped<ITitresLecture, TitresLecture>();
        services.AddScoped<IHistoriqueCoursLecture, HistoriqueCoursLecture>();
        services.AddScoped<ILectureCalculs, LectureCalculs>();
        services.AddScoped<ILectureCalendrier, CalendrierLecture>();
        services.AddScoped<ITitresAdminLecture, TitresAdminLecture>();
        services.AddScoped<IMarcheAdminLecture, MarcheAdminLecture>();
        services.AddScoped<IJoursNonOuvresLecture, JoursNonOuvresLecture>();
        services.AddScoped<IFraisBourseLecture, FraisBourseLecture>();
        services.AddScoped<ICompteursLecture, CompteursLecture>();
        services.AddScoped<IBulletinsLecture, BulletinsLecture>();
        services.AddScoped<ISyntheseSeancesLecture, SyntheseSeancesLecture>();
        services.AddSingleton<ILecteurPdf, LecteurPdfPig>();

        // Annonces : la page publique est gardée en mémoire quelques minutes.
        services.AddScoped<IAnnoncesEcriture, AnnoncesEcriture>();
        services.AddScoped<IAnnoncesLecture, AnnoncesLecture>();
        services.AddSingleton<IMemoireAnnonces, MemoireAnnonces>();

        // Affiche de l'accueil : les titres choisis dans la configuration, gardés en mémoire quelques minutes.
        services.Configure<OptionsAffiche>(configuration.GetSection(OptionsAffiche.Section));
        services.AddScoped<IAfficheLecture, AfficheLecture>();
        services.AddSingleton<IMemoireAffiche, MemoireAffiche>();

        // Aperçu des liens partagés : l'image est dessinée à la demande, puis gardée en mémoire.
        services.AddSingleton<IDessinApercu, DessinApercuSkia>();
        services.AddSingleton<IMemoireApercus, MemoireApercus>();

        // Compteur « en ligne » : en mémoire, une seule instance pour toute l'API.
        services.Configure<OptionsPresence>(configuration.GetSection(OptionsPresence.Section));
        services.AddSingleton<IRegistrePresence, RegistrePresenceMemoire>();

        // Récupération du bulletin de la cote sur le site de la BVMAC (la tâche programmée est dans l'API).
        services.Configure<OptionsImportAutomatique>(configuration.GetSection(OptionsImportAutomatique.Section));
        services.AddSingleton<ISourceBulletins, SourceBulletinsBvmac>();
        services.AddSingleton<IEtatImportAutomatique, EtatImportAutomatiqueMemoire>();
        services.AddSingleton<IReglagesImportAutomatique, ReglagesImportAutomatique>();

        // Wouri : quota du jour en mémoire ; réglages dans la table parametre. L'IA de Google (Gemini, offre gratuite)
        // si sa clé est configurée (secret Wouri:Gemini:CleApi) ; sinon la fausse IA d'essai (aucun appel, aucun coût).
        services.Configure<OptionsWouri>(configuration.GetSection(OptionsWouri.Section));
        services.AddSingleton<IQuotaWouri, QuotaWouriMemoire>();
        services.AddScoped<IReglagesWouriLecture, ReglagesWouriLecture>();
        if (string.IsNullOrWhiteSpace(configuration[$"{OptionsWouri.Section}:Gemini:CleApi"]))
            services.AddSingleton<IAssistantIa, WouriEssai>();
        else
            services.AddSingleton<IAssistantIa, WouriGemini>();
        return services;
    }
}
