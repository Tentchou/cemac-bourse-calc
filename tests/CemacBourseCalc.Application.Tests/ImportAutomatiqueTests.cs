using CemacBourseCalc.Application.Bulletins.Commands.ImporterBulletinsPublies;
using CemacBourseCalc.Application.Bulletins.Common;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletin;
using CemacBourseCalc.Application.Common;
using CemacBourseCalc.Application.Common.Masse;
using CemacBourseCalc.Application.Common.Pagination;
using CemacBourseCalc.Application.Bulletins.Commands.CompleterSyntheseSeance;
using CemacBourseCalc.Application.Bulletins.Commands.EnregistrerSeance;
using CemacBourseCalc.Application.Bulletins.Queries.AnalyserBulletinPublie;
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
        Assert.Null(ControleBulletinAutomatique.Raison(Analyse(), Seance, 0));
        Assert.Contains("coupon", ControleBulletinAutomatique.Raison(Analyse(identique: false), Seance, 0));
        Assert.Contains("Titre inconnu", ControleBulletinAutomatique.Raison(Analyse(probleme: "Titre inconnu"), Seance, 0));
        Assert.Contains("déjà", ControleBulletinAutomatique.Raison(Analyse(deja: 3), Seance, 0));
        Assert.Contains("porte la séance", ControleBulletinAutomatique.Raison(Analyse(seance: Seance.AddDays(-1)), Seance, 0));
    }

    [Fact]
    public async Task Un_passage_importe_dans_l_ordre_et_s_arrete_a_la_premiere_seance_a_verifier()
    {
        var bulletins = new[] { new DateOnly(2026, 11, 20), new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 8) }
            .Select(d => new BulletinPublie(d, new Uri($"https://{Hote}/BOC-{d:yyyyMMdd}.pdf"))).ToList();
        var analyses = new Dictionary<int, BulletinAnalyseDto>
        {
            [2] = Analyse(new DateOnly(2026, 12, 2)),
            [3] = Analyse(new DateOnly(2026, 12, 3), probleme: "Titre inconnu"),
            [4] = Analyse(new DateOnly(2026, 12, 4)),
        };
        var envoyes = new FauxEnvoi(analyses);
        var etat = new FauxEtat();
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource(bulletins), new FauxMarche(new DateOnly(2026, 11, 20)), etat, new FauxReglages(new DateOnly(2026, 12, 7)), envoyes, TimeProvider.System, new FaussesSyntheses());

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal([SeanceImportAutomatiqueDto.Importee, SeanceImportAutomatiqueDto.AVerifier], rapport.Seances.Select(s => s.Statut));
        Assert.Equal(new DateOnly(2026, 12, 3), rapport.Seances[1].DateSeance);
        Assert.Equal(1, envoyes.Imports); // le 4/12 attend que le 3/12 soit vérifié ; le 8/12 est dans le futur
        Assert.Same(rapport, etat.Dernier);
    }

    /// <summary>Le cas réel du 23 et du 24/12/2026 : un seul coupon différent bloquait la séance et toutes les suivantes.</summary>
    [Fact]
    public async Task Un_coupon_different_est_signale_sans_bloquer_les_seances_suivantes()
    {
        var liste = new[] { new DateOnly(2026, 12, 23), new DateOnly(2026, 12, 24) }
            .Select(d => new BulletinPublie(d, new Uri($"https://{Hote}/BOC-{d:yyyyMMdd}.pdf"))).ToList();
        var envoi = new FauxEnvoi(new() { [23] = Analyse(new DateOnly(2026, 12, 23), identique: false), [24] = Analyse(new DateOnly(2026, 12, 24)) });
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource(liste), new FauxMarche(new DateOnly(2026, 12, 22)), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 27)), envoi, TimeProvider.System, new FaussesSyntheses());

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal([SeanceImportAutomatiqueDto.ImporteeAvecEcart, SeanceImportAutomatiqueDto.Importee], rapport.Seances.Select(s => s.Statut));
        Assert.Contains("ECMR (BVMAC 18698,63, notre calcul 18000,00)", rapport.Seances[0].Detail);
        Assert.Equal(2, envoi.Imports);
    }

    [Fact]
    public void Au_dela_du_maximum_de_coupons_differents_la_seance_reste_a_verifier()
    {
        var une = Analyse(identique: false);
        var trois = une with { Lignes = [une.Lignes[0], une.Lignes[0], une.Lignes[0]] };
        Assert.Null(ControleBulletinAutomatique.Raison(une, Seance, 2));
        Assert.Contains("3 coupon", ControleBulletinAutomatique.Raison(trois, Seance, 2));
    }

    /// <summary>
    /// Le cas réel de décembre 2026 : sur le site, « séance du 04 décembre » pointait vers le PDF du 08/12.
    /// Le 08/12 est entré en base, puis le 04/12 et le 07/12 ont été sautés. Ils sont maintenant rattrapés :
    /// le lien faux est signalé sans téléchargement, et le passage continue jusqu'au 07/12.
    /// </summary>
    [Fact]
    public async Task Une_seance_manquee_est_rattrapee_et_un_lien_faux_ne_bloque_pas_la_suite()
    {
        static BulletinPublie Publie(int jour, int pdf) => new(new DateOnly(2026, 12, jour), new Uri($"https://{Hote}/BOC-202612{pdf:00}.pdf"));
        var liste = new[] { Publie(1, 1), Publie(2, 2), Publie(3, 3), Publie(4, 8), Publie(7, 7), Publie(8, 8), Publie(9, 9), Publie(10, 10), Publie(11, 11) };
        var enBase = new[] { 1, 2, 3, 8, 9, 10, 11 }.Select(j => new DateOnly(2026, 12, j)).ToArray();
        var source = new FausseSource(liste);
        var envoi = new FauxEnvoi(new() { [7] = Analyse(new DateOnly(2026, 12, 7)) });
        var handler = new ImporterBulletinsPubliesCommandHandler(source, new FauxMarche(enBase), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 14)), envoi, TimeProvider.System, new FaussesSyntheses());

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal([new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 7)], rapport.Seances.Select(s => s.DateSeance));
        Assert.Equal(SeanceImportAutomatiqueDto.LienFaux, rapport.Seances[0].Statut);
        Assert.Contains("Lien faux", rapport.Seances[0].Detail);
        Assert.Contains("08/12/2026", rapport.Seances[0].Detail);
        Assert.Equal(SeanceImportAutomatiqueDto.Importee, rapport.Seances[1].Statut);
        Assert.Equal(1, envoi.Imports);
        Assert.Equal([7], source.Telecharges); // le PDF du 08/12, déjà en base, n'est pas retéléchargé
        Assert.Equal(new DateOnly(2026, 12, 11), rapport.DerniereSeanceEnBase);
    }

    [Fact]
    public async Task Un_PDF_qui_porte_une_autre_seance_est_signale_et_le_passage_continue()
    {
        var liste = new[] { new BulletinPublie(new DateOnly(2026, 12, 4), new Uri($"https://{Hote}/a.pdf")), new BulletinPublie(new DateOnly(2026, 12, 7), new Uri($"https://{Hote}/b.pdf")) };
        // Le PDF annoncé pour le 04/12 porte la séance du 05/12 ; celui du 07/12 est bon.
        var source = new FausseSource(liste) { Contenus = { [liste[0].Adresse] = 5 } };
        var envoi = new FauxEnvoi(new() { [5] = Analyse(new DateOnly(2026, 12, 5)), [7] = Analyse(new DateOnly(2026, 12, 7)) });
        var handler = new ImporterBulletinsPubliesCommandHandler(source, new FauxMarche(new DateOnly(2026, 12, 3)), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 8)), envoi, TimeProvider.System, new FaussesSyntheses());

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal([SeanceImportAutomatiqueDto.LienFaux, SeanceImportAutomatiqueDto.Importee], rapport.Seances.Select(s => s.Statut));
        Assert.Contains("05/12/2026", rapport.Seances[0].Detail);
        Assert.Equal(1, envoi.Imports); // le PDF du 05/12 n'est pas importé sous une autre date
    }

    [Fact]
    public async Task Une_seance_manquee_depuis_plus_de_JoursRattrapage_n_est_plus_cherchee()
    {
        var liste = new[] { new DateOnly(2026, 10, 30), new DateOnly(2026, 12, 7) }
            .Select(d => new BulletinPublie(d, new Uri($"https://{Hote}/BOC-{d:yyyyMMdd}.pdf"))).ToList();
        var source = new FausseSource(liste);
        var envoi = new FauxEnvoi(new() { [7] = Analyse(new DateOnly(2026, 12, 7)) });
        var handler = new ImporterBulletinsPubliesCommandHandler(source, new FauxMarche(new DateOnly(2026, 12, 4)), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 8)), envoi, TimeProvider.System, new FaussesSyntheses());

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal(new DateOnly(2026, 12, 7), Assert.Single(rapport.Seances).DateSeance);
        Assert.Equal([7], source.Telecharges);
    }

    [Fact]
    public async Task Un_import_refuse_ligne_par_ligne_laisse_la_seance_a_verifier()
    {
        var publie = new BulletinPublie(Seance, new Uri($"https://{Hote}/BOC-20261204.pdf"));
        var envoi = new FauxEnvoi(new() { [4] = Analyse() }) { Refuser = true };
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource([publie]), new FauxMarche(new DateOnly(2026, 12, 3)), new FauxEtat(), new FauxReglages(Seance), envoi, TimeProvider.System, new FaussesSyntheses());

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal(SeanceImportAutomatiqueDto.AVerifier, Assert.Single(rapport.Seances).Statut);
    }

    [Fact]
    public async Task Deux_passages_en_meme_temps_le_second_ne_fait_rien()
    {
        var etat = new FauxEtat { EnCours = true };
        var envoi = new FauxEnvoi([]);
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource(null), new FauxMarche(), etat, new FauxReglages(Seance), envoi, TimeProvider.System, new FaussesSyntheses());

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal(ImporterBulletinsPubliesCommandHandler.MessageDejaEnCours, rapport.Erreur);
        Assert.Equal(0, envoi.Imports);
        Assert.True(etat.EnCours); // le verrou de l'autre passage n'est pas libéré par erreur
    }

    [Fact]
    public async Task Site_injoignable_rien_n_est_importe_et_le_rapport_le_dit()
    {
        var handler = new ImporterBulletinsPubliesCommandHandler(new FausseSource(null), new FauxMarche(), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 7)), new FauxEnvoi([]), TimeProvider.System, new FaussesSyntheses());
        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);
        Assert.Empty(rapport.Seances);
        Assert.NotNull(rapport.Erreur);
    }

    /// <summary>
    /// Les séances enregistrées avant la lecture de la synthèse la reçoivent au passage suivant, sans toucher aux cours.
    /// Le 04/12 annoncé avec le PDF du 08/12 (lien faux) : ce PDF, téléchargé une fois, complète le 08/12, la date qu'il porte.
    /// </summary>
    [Fact]
    public async Task Les_seances_deja_en_base_recoivent_la_synthese_de_leur_bulletin()
    {
        static BulletinPublie Publie(int jour, int pdf) => new(new DateOnly(2026, 12, jour), new Uri($"https://{Hote}/BOC-202612{pdf:00}.pdf"));
        var liste = new[] { Publie(1, 1), Publie(2, 2), Publie(3, 3), Publie(4, 8), Publie(8, 8) };
        var enBase = new[] { 1, 2, 3, 4, 8 }.Select(j => new DateOnly(2026, 12, j)).ToArray();
        var source = new FausseSource(liste);
        var envoi = new FauxEnvoi(new() { [2] = Analyse(new DateOnly(2026, 12, 2)), [3] = Analyse(new DateOnly(2026, 12, 3)), [8] = Analyse(new DateOnly(2026, 12, 8)) });
        var syntheses = new FaussesSyntheses(new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 8));
        var handler = new ImporterBulletinsPubliesCommandHandler(source, new FauxMarche(enBase), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 9)), envoi, TimeProvider.System, syntheses);

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal([new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 8)], rapport.Seances.Select(s => s.DateSeance));
        Assert.All(rapport.Seances, s => Assert.Equal(SeanceImportAutomatiqueDto.SyntheseAjoutee, s.Statut));
        Assert.Contains("n° 2650", rapport.Seances[0].Detail);
        Assert.Equal([new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 8)], envoi.Completees);
        Assert.Equal(0, envoi.Imports);
        Assert.Equal([2, 3, 8], source.Telecharges); // le PDF du 08/12, annoncé aussi pour le 04/12, n'est téléchargé qu'une fois
    }

    /// <summary>Le 04/12 et le 08/12 sans synthèse, un seul PDF annoncé pour les deux : seul le 08/12, sa vraie date, est complété.</summary>
    [Fact]
    public async Task Un_PDF_annonce_pour_deux_seances_ne_complete_que_la_sienne()
    {
        var pdf08 = new Uri($"https://{Hote}/BOC-20261208.pdf");
        var liste = new[] { new BulletinPublie(new DateOnly(2026, 12, 4), pdf08), new BulletinPublie(new DateOnly(2026, 12, 8), pdf08) };
        var source = new FausseSource(liste) { Contenus = { [pdf08] = 8 } };
        var envoi = new FauxEnvoi(new() { [8] = Analyse(new DateOnly(2026, 12, 8)) });
        var syntheses = new FaussesSyntheses(new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 8));
        var handler = new ImporterBulletinsPubliesCommandHandler(source, new FauxMarche(new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 8)), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 9)), envoi, TimeProvider.System, syntheses);

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Equal([new DateOnly(2026, 12, 8)], envoi.Completees);
        Assert.Single(source.Telecharges);
        Assert.Equal(new DateOnly(2026, 12, 8), Assert.Single(rapport.Seances).DateSeance);
    }

    [Fact]
    public async Task Un_PDF_qui_porte_une_autre_seance_ne_complete_rien()
    {
        var liste = new[] { new BulletinPublie(new DateOnly(2026, 12, 2), new Uri($"https://{Hote}/a.pdf")) };
        var source = new FausseSource(liste) { Contenus = { [liste[0].Adresse] = 5 } };
        var envoi = new FauxEnvoi(new() { [5] = Analyse(new DateOnly(2026, 12, 5)) });
        var handler = new ImporterBulletinsPubliesCommandHandler(source, new FauxMarche(new DateOnly(2026, 12, 2)), new FauxEtat(), new FauxReglages(new DateOnly(2026, 12, 9)), envoi, TimeProvider.System, new FaussesSyntheses(new DateOnly(2026, 12, 2)));

        var rapport = await handler.Handle(new ImporterBulletinsPubliesCommand(), default);

        Assert.Empty(rapport.Seances);
        Assert.Empty(envoi.Completees);
    }

    [Fact]
    public async Task Recuperer_une_seance_au_lien_faux_dit_de_deposer_le_bon_PDF()
    {
        var liste = new[] { new BulletinPublie(new DateOnly(2026, 12, 4), new Uri($"https://{Hote}/BOC-20261208.pdf")) };
        var source = new FausseSource(liste) { Contenus = { [liste[0].Adresse] = 8 } };
        var handler = new AnalyserBulletinPublieQueryHandler(source, new FauxEnvoi(new() { [8] = Analyse(new DateOnly(2026, 12, 8)) }));

        var analyse = await handler.Handle(new AnalyserBulletinPublieQuery(new DateOnly(2026, 12, 4)), default);

        Assert.False(analyse.Reussi);
        Assert.Contains("Lien faux", analyse.Message);
        Assert.Contains("08/12/2026", analyse.Message);
    }

    /// <summary>Les séances en base sans synthèse (après la date demandée).</summary>
    private sealed class FaussesSyntheses(params DateOnly[] sans) : ISyntheseSeancesLecture
    {
        public Task<IReadOnlyList<DateOnly>> SeancesSansSyntheseAsync(DateOnly depuis, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DateOnly>>(sans.Where(d => d > depuis).Order().ToList());
    }

    /// <summary>Le PDF « téléchargé » contient un jour : celui de la séance, ou celui fixé pour son adresse.</summary>
    private sealed class FausseSource(IReadOnlyList<BulletinPublie>? liste) : ISourceBulletins
    {
        public Dictionary<Uri, int> Contenus { get; } = [];
        public List<int> Telecharges { get; } = [];

        public Task<Result<IReadOnlyList<BulletinPublie>>> ListerAsync(CancellationToken ct) =>
            Task.FromResult(liste is null ? Result<IReadOnlyList<BulletinPublie>>.Echec("Le site de la BVMAC ne répond pas.") : Result<IReadOnlyList<BulletinPublie>>.Succes(liste));

        public Task<Result<byte[]>> TelechargerAsync(BulletinPublie bulletin, CancellationToken ct)
        {
            var jour = Contenus.TryGetValue(bulletin.Adresse, out var j) ? j : bulletin.DateSeance.Day;
            Telecharges.Add(bulletin.DateSeance.Day);
            return Task.FromResult(Result<byte[]>.Succes([(byte)jour]));
        }
    }

    /// <summary>Les séances en base, de la plus récente à la plus ancienne, comme la vraie lecture.</summary>
    private sealed class FauxMarche(params DateOnly[] seances) : IMarcheAdminLecture
    {
        public Task<IReadOnlyList<DateOnly>> SeancesAsync(int nombre, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DateOnly>>(seances.OrderDescending().Take(nombre).ToList());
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
        public int JoursRattrapage => 31;
        public int MaximumCouponsDifferents => 2;
    }

    /// <summary>Le PDF « téléchargé » contient le jour de la séance : l'analyse correspondante est rendue.</summary>
    private sealed class FauxEnvoi(Dictionary<int, BulletinAnalyseDto> analyses) : ISender
    {
        public int Imports { get; private set; }
        public List<DateOnly> Completees { get; } = [];
        public bool Refuser { get; init; }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            object reponse = request switch
            {
                AnalyserBulletinQuery q => Result<BulletinAnalyseDto>.Succes(analyses[q.Contenu[0]]),
                EnregistrerSeanceCommand => Importer(),
                CompleterSyntheseSeanceCommand c => Completer(c.DateSeance),
                _ => throw new NotSupportedException(request.GetType().Name),
            };
            return Task.FromResult((TResponse)reponse);
        }

        private Result<bool> Completer(DateOnly date)
        {
            Completees.Add(date);
            return Result<bool>.Succes(true);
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
