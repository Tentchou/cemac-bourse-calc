using CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;
using CemacBourseCalc.Application.Bulletins.Common;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Masse;
using CemacBourseCalc.Application.Common.Pagination;
using CemacBourseCalc.Application.Titres.Commands.AjouterCoursEnMasse;
using CemacBourseCalc.Application.Titres.Dtos;
using CemacBourseCalc.Application.Titres.Interfaces;
using CemacBourseCalc.Application.Titres.Queries.ListerCoursAdmin;
using CemacBourseCalc.Application.Titres.Queries.ListerDividendesAdmin;
using CemacBourseCalc.Infrastructure.Bulletins;
using MediatR;

namespace CemacBourseCalc.Application.Tests;

public class ImportAutomatiqueTests
{
    private const string Hote = "www.bvm-ac.org";

    // Extrait au format de la page de la BVMAC (liens, intitulés, mois accentués, « 1er »).
    private const string Page = """
        <h3>BOC Décembre 2026</h3>
        <a href="https://www.bvm-ac.org/wp-content/uploads/2026/12/BOC-20261204.pdf">BOC Séance de cotation du 04 décembre 2026</a>
        <a href="https://www.bvm-ac.org/wp-content/uploads/2026/12/BOC-20261201.pdf">BOC Séance de cotation du 1er décembre 2026</a>
        <a href="https://www.bvm-ac.org/wp-content/uploads/2026/11/BOC-20261126-1.pdf"><strong>BOC S&eacute;ance de cotation du 26 novembre 2026</strong></a>
        <a href="https://www.bvm-ac.org/wp-content/uploads/2026/04/BOC-20260427.pdf">BOC Séance de cotation du 25 avril 2026</a>
        <a href="http://www.bvm-ac.org/wp-content/uploads/2026/11/BOC-20261125.pdf">BOC Séance de cotation du 25 novembre 2026</a>
        <a href="https://ailleurs.example/BOC-20261124.pdf">BOC Séance de cotation du 24 novembre 2026</a>
        <a href="https://www.bvm-ac.org/wp-content/uploads/2026/11/rapport.pdf">Rapport annuel 2025</a>
        <a href="https://www.bvm-ac.org/wp-content/uploads/2026/02/x.pdf">BOC Séance de cotation du 31 février 2026</a>
        """;

    [Fact]
    public void La_page_de_la_BVMAC_donne_les_seances_datees_par_leur_intitule()
    {
        var liste = ListeBulletinsBvmac.Lire(Page, Hote);

        Assert.Equal([new DateOnly(2026, 4, 25), new DateOnly(2026, 11, 26), new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 4)],
            liste.Select(b => b.DateSeance));
        // La date vient de l'intitulé, pas du nom du fichier (25 avril → BOC-20260427.pdf).
        Assert.EndsWith("BOC-20260427.pdf", liste[0].Adresse.ToString());
        // http, autre hôte, autre document, date impossible : écartés.
        Assert.DoesNotContain(liste, b => b.DateSeance.Day is 24 or 25 && b.DateSeance.Month == 11);
    }

    [Fact]
    public void Les_horaires_suivent_l_heure_de_Douala()
    {
        var douala = TimeZoneInfo.FindSystemTimeZoneById("Africa/Douala");
        var horaires = HorairesPassage.Lire(["17:30", "08:00", "21:30", "pas une heure", "17:30"]);
        Assert.Equal([new TimeOnly(8, 0), new TimeOnly(17, 30), new TimeOnly(21, 30)], horaires);

        // 16 h 00 à Douala (15 h UTC) → 17 h 30 à Douala, soit 16 h 30 UTC.
        Assert.Equal(new DateTimeOffset(2026, 12, 7, 16, 30, 0, TimeSpan.Zero),
            HorairesPassage.Prochain(new DateTimeOffset(2026, 12, 7, 15, 0, 0, TimeSpan.Zero), horaires, douala));
        // Après 21 h 30 → le lendemain à 8 h (7 h UTC).
        Assert.Equal(new DateTimeOffset(2026, 12, 8, 7, 0, 0, TimeSpan.Zero),
            HorairesPassage.Prochain(new DateTimeOffset(2026, 12, 7, 21, 0, 0, TimeSpan.Zero), horaires, douala));
    }

    private static readonly DateOnly Seance = new(2026, 12, 4);

    private static BulletinAnalyseDto Analyse(DateOnly? seance = null, bool identique = true, string? probleme = null, int deja = 0) =>
        new(2650, seance ?? Seance, deja,
            [new LigneBulletinDto("CM0000000001", "ECMR", "Obligation", Guid.NewGuid(), 100m, 10, 18698.63m,
                new ControleCouponCouruDto(seance ?? Seance, 18698.63m, null, identique ? 18698.63m : 18000m, identique ? 0m : 698.63m, identique, null), probleme)],
            [], [], probleme is null && deja == 0);

    [Fact]
    public void Seul_un_bulletin_sans_aucun_ecart_passe_sans_intervention()
    {
        Assert.Null(ControleBulletinAutomatique.Raison(Analyse(), Seance));
        Assert.Contains("coupon", ControleBulletinAutomatique.Raison(Analyse(identique: false), Seance));
        Assert.Contains("inconnu", ControleBulletinAutomatique.Raison(Analyse(probleme: "Titre inconnu"), Seance));
        Assert.Contains("déjà", ControleBulletinAutomatique.Raison(Analyse(deja: 3), Seance));
        Assert.Contains("porte la séance", ControleBulletinAutomatique.Raison(Analyse(seance: Seance.AddDays(-1)), Seance));
    }

    [Fact]
    public async Task Un_passage_importe_dans_l_ordre_et_s_arrete_a_la_premiere_seance_a_verifier()
    {
        var bulletins = new[] { new DateOnly(2026, 11, 20), new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 8) }
            .Select(d => new BulletinPublie(d, new Uri($"https://{Hote}/BOC-{d:yyyyMMdd}.pdf"))).ToList();
        var analyses = new Dictionary<int, BulletinAnalyseDto>
        {
            [2] = Analyse(new DateOnly(2026, 12, 2)),
            [3] = Analyse(new DateOnly(2026, 12, 3), identique: false),
            [4] = Analyse(new DateOnly(2026, 12, 4)),
        };
        var envoyes = new FauxEnvoi(analyses);
        var etat = new FauxEtat();
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource(bulletins), new FauxMarche(new DateOnly(2026, 11, 20)), etat, new FauxReglages(new DateOnly(2026, 12, 7)), envoyes, TimeProvider.System);

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal([SeanceImportAutomatiqueDto.Importee, SeanceImportAutomatiqueDto.AVerifier], rapport.Seances.Select(s => s.Statut));
        Assert.Equal(new DateOnly(2026, 12, 3), rapport.Seances[1].DateSeance);
        Assert.Equal(1, envoyes.Imports); // le 4/12 attend que le 3/12 soit vérifié ; le 8/12 est dans le futur
        Assert.Same(rapport, etat.Dernier);
    }

    [Fact]
    public async Task Un_import_refuse_ligne_par_ligne_laisse_la_seance_a_verifier()
    {
        var publie = new BulletinPublie(Seance, new Uri($"https://{Hote}/BOC-20261204.pdf"));
        var envoi = new FauxEnvoi(new() { [4] = Analyse() }) { Refuser = true };
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource([publie]), new FauxMarche(new DateOnly(2026, 12, 3)), new FauxEtat(), new FauxReglages(Seance), envoi, TimeProvider.System);

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal(SeanceImportAutomatiqueDto.AVerifier, Assert.Single(rapport.Seances).Statut);
    }

    [Fact]
    public async Task Deux_passages_en_meme_temps_le_second_ne_fait_rien()
    {
        var etat = new FauxEtat { EnCours = true };
        var envoi = new FauxEnvoi([]);
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource(null), new FauxMarche(null), etat, new FauxReglages(Seance), envoi, TimeProvider.System);

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal(ImporterBulletinsPubliesCommandHandler.MessageDejaEnCours, rapport.Erreur);
        Assert.Equal(0, envoi.Imports);
        Assert.True(etat.EnCours); // le verrou de l'autre passage n'est pas libéré par erreur
    }

    [Fact]
    public async Task Site_injoignable_rien_n_est_importe_et_le_rapport_le_dit()
    {
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource(null), new FauxMarche(null), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 7)), new FauxEnvoi([]), TimeProvider.System);
        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);
        Assert.Empty(rapport.Seances);
        Assert.NotNull(rapport.Erreur);
    }

    private sealed class FausseSource(IReadOnlyList<BulletinPublie>? liste) : ISourceBulletins
    {
        public Task<Result<IReadOnlyList<BulletinPublie>>> ListerAsync(CancellationToken ct) =>
            Task.FromResult(liste is null ? Result<IReadOnlyList<BulletinPublie>>.Echec("Le site de la BVMAC ne répond pas.") : Result<IReadOnlyList<BulletinPublie>>.Succes(liste));

        public Task<Result<byte[]>> TelechargerAsync(BulletinPublie bulletin, CancellationToken ct) =>
            Task.FromResult(Result<byte[]>.Succes([(byte)bulletin.DateSeance.Day]));
    }

    private sealed class FauxMarche(DateOnly? derniere) : IMarcheAdminLecture
    {
        public Task<IReadOnlyList<DateOnly>> SeancesAsync(int nombre, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DateOnly>>(derniere is { } d ? [d] : []);
        public Task<PageDto<CoursAdminLigne>> CoursAsync(ListerCoursAdminQuery q, CancellationToken ct) => throw new NotSupportedException();
        public Task<PageDto<DividendeAdminDto>> DividendesAsync(ListerDividendesAdminQuery q, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxEtat : IEtatImportAutomatique
    {
        public bool EnCours { get; set; }
        public RapportImportAutomatiqueDto? Dernier { get; private set; }
        public void Noter(RapportImportAutomatiqueDto rapport) => Dernier = rapport;
        public bool Commencer() => !EnCours && (EnCours = true);
        public void Terminer() => EnCours = false;
    }

    private sealed class FauxReglages(DateOnly aujourdhui) : IReglagesImportAutomatique
    {
        public DateOnly Aujourdhui() => aujourdhui;
        public int MaximumParPassage => 5;
    }

    /// <summary>Le PDF « téléchargé » contient le jour de la séance : l'analyse correspondante est rendue.</summary>
    private sealed class FauxEnvoi(Dictionary<int, BulletinAnalyseDto> analyses) : ISender
    {
        public int Imports { get; private set; }
        public bool Refuser { get; init; }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            object reponse = request switch
            {
                AnalyserBulletinQuery q => Result<BulletinAnalyseDto>.Succes(analyses[q.Contenu[0]]),
                AjouterCoursEnMasseCommand => Importer(),
                _ => throw new NotSupportedException(request.GetType().Name),
            };
            return Task.FromResult((TResponse)reponse);
        }

        private Result<ResultatMasseDto> Importer()
        {
            Imports++;
            return Refuser
                ? Result<ResultatMasseDto>.Succes(new ResultatMasseDto(1, 0, [new ErreurLigneDto(1, ["Cours invalide."])]), "Rien n'a été enregistré : 1 ligne(s) à corriger sur 1.")
                : Result<ResultatMasseDto>.Succes(new ResultatMasseDto(1, 1, []));
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
