using CemacBourseCalc.Application.Annonces.Dtos;
using CemacBourseCalc.Application.Apercus.Common;
using CemacBourseCalc.Application.Titres.Dtos;
using CemacBourseCalc.Infrastructure.Apercus;
using SkiaSharp;

namespace CemacBourseCalc.Application.Tests;

/// <summary>L'aperçu d'un lien partagé : ses textes, et l'image dessinée.</summary>
public class ApercusTests
{
    private static readonly FicheTitreDto Ecmr = new(Guid.NewGuid(), "CM0000020305", "ECMR 6,25% NET 2022-2029", "État du Cameroun", "CM", "Obligation",
        10_000m, "Actif", 98.5m, new DateOnly(2026, 12, 24),
        new FicheObligationDto(6.25m, "Annuelle", "AmortissementConstant", new(2022, 5, 27), null, new(2029, 5, 27), "EXACT_365", "Net"), null);

    private static FicheTitreDto Action(params DividendeDto[] dividendes) => new(Guid.NewGuid(), "CM0000010025", "SOCAPALM", "Société Camerounaise de Palmeraies",
        "CM", "Action", null, "Actif", 48_500m, new DateOnly(2026, 12, 24), null, new FicheActionDto(4_575_788, dividendes, []));

    private static AnnonceEntiereDto Annonce(string titre, string texte, params ImageAnnonceRefDto[] images) =>
        new(Guid.NewGuid(), "Societe", new DateOnly(2026, 12, 29), titre, texte, null, null, null, null, "Communiqué de la BVMAC", null, images, null);

    [Fact]
    public void Une_obligation_dit_ce_qui_ne_change_pas_et_jamais_son_cours()
    {
        var (apercu, image) = ComposerApercu.Titre(Ecmr);

        Assert.Equal("ECMR 6,25\u00a0% NET 2022-2029", apercu.Titre);
        Assert.Equal("ECMR 6,25\u00a0% 2022-2029", image.Titre);
        Assert.Equal([new("Taux", "6,25\u00a0% net"), new("Échéance", "27/05/2029"), new("Nominal", "10\u00a0000\u00a0FCFA")], image.Faits);
        Assert.DoesNotContain("98,5", apercu + image.ToString());
        Assert.Equal(apercu.Version, ComposerApercu.Titre(Ecmr with { DernierCours = 101m }).Apercu.Version);
    }

    [Fact]
    public void Une_action_additionne_les_versements_du_dernier_exercice()
    {
        var image = ComposerApercu.Titre(Action(new(2025, 1_500m, null, null, null), new(2025, 825m, null, null, null), new(2024, 9_999m, null, null, null))).Image;
        Assert.Equal(new FaitApercu("Dividende brut 2025", "2\u00a0325\u00a0FCFA"), image.Faits[0]);
        Assert.Equal([new FaitApercu("Cotée à", "BVMAC")], ComposerApercu.Titre(Action()).Image.Faits);
    }

    [Fact]
    public void Une_annonce_change_de_version_avec_son_titre_ou_sa_photo()
    {
        var annonce = Annonce("SEMC : 1 action deviendra 16 actions", "Un texte.");
        var version = ComposerApercu.Annonce(annonce).Apercu.Version;
        Assert.NotEqual(version, ComposerApercu.Annonce(annonce with { Titre = "Autre" }).Apercu.Version);
        Assert.NotEqual(version, ComposerApercu.Annonce(annonce with { Images = [new(Guid.NewGuid(), null)] }).Apercu.Version);
    }

    [Fact]
    public void La_description_d_une_annonce_est_courte_et_coupee_entre_deux_mots()
    {
        var description = ComposerApercu.Annonce(Annonce("Titre", string.Join("\n\n", Enumerable.Repeat("mot suivant", 60)))).Apercu.Description;
        Assert.InRange(description.Length, 150, ComposerApercu.DescriptionMaximum);
        Assert.Matches("(mot|suivant)…$", description);
        Assert.DoesNotContain('\n', description);
    }

    [Fact]
    public void Chaque_image_est_un_jpg_leger_de_1200_par_630()
    {
        using var dessin = new DessinApercuSkia();
        var dossier = Environment.GetEnvironmentVariable("CBC_APERCUS"); // pour les regarder : dossier où les écrire
        var longue = string.Join(' ', Enumerable.Repeat("Une annonce au titre vraiment très long", 4));
        (string Nom, ImageApercu Image, byte[]? Photo)[] cas =
        [
            ("obligation", ComposerApercu.Titre(Ecmr).Image, null),
            ("obligation-longue", ComposerApercu.Titre(Ecmr with { Nom = "EOG MT 7,00% NET 2024-2030-II", Pays = "GA", Emetteur = "Banque de Développement des États de l'Afrique Centrale" }).Image, null),
            ("action", ComposerApercu.Titre(Action(new DividendeDto(2025, 2_325m, null, null, null))).Image, null),
            ("pays-sans-paysage", ComposerApercu.Titre(Action() with { Pays = "TD", Isin = "TD", Nom = "Titre du Tchad" }).Image, null),
            ("annonce", ComposerApercu.Annonce(Annonce("SEMC : 1 action deviendra 16 actions", "x")).Image, null),
            ("annonce-longue", ComposerApercu.Annonce(Annonce(longue, "x")).Image, null),
            ("photo-haute", ComposerApercu.Annonce(Annonce("SEMC : 1 action deviendra 16 actions", "x", new ImageAnnonceRefDto(Guid.NewGuid(), null))).Image, Photo(675, 1200)),
            ("photo-large", ComposerApercu.Annonce(Annonce(longue, "x", new ImageAnnonceRefDto(Guid.NewGuid(), null))).Image, Photo(1600, 900)),
            ("photo-illisible", ComposerApercu.Annonce(Annonce("Une photo abîmée", "x", new ImageAnnonceRefDto(Guid.NewGuid(), null))).Image, [1, 2, 3]),
        ];
        foreach (var (nom, image, photo) in cas)
        {
            var jpg = dessin.Dessiner(image, photo);
            if (dossier is not null) File.WriteAllBytes(Path.Combine(dossier, nom + ".jpg"), jpg);
            using var lue = SKBitmap.Decode(jpg);
            Assert.Equal((1200, 630), (lue.Width, lue.Height));
            Assert.InRange(jpg.Length, 10_000, 300_000); // au-delà, WhatsApp peut refuser l'image
        }
    }

    [Fact]
    public async Task Une_image_n_est_dessinee_qu_une_fois_et_la_memoire_reste_bornee()
    {
        using var memoire = new MemoireApercus();
        var dessins = 0;
        Task<byte[]> Lire(string version) => memoire.LireOuDessinerAsync(version, () => { dessins++; return Task.FromResult(new byte[] { 1 }); }, default);

        await Task.WhenAll(Lire("a"), Lire("a"), Lire("a"));
        Assert.Equal(1, dessins);

        for (var i = 0; i < MemoireApercus.Maximum; i++) await Lire($"v{i}");
        await Lire("a"); // la plus ancienne a laissé sa place
        Assert.Equal(MemoireApercus.Maximum + 2, dessins);
    }

    private static byte[] Photo(int largeur, int hauteur)
    {
        using var image = new SKBitmap(largeur, hauteur);
        image.Erase(new SKColor(0x10, 0x52, 0x33));
        using var jpg = image.Encode(SKEncodedImageFormat.Jpeg, 80);
        return jpg.ToArray();
    }
}
