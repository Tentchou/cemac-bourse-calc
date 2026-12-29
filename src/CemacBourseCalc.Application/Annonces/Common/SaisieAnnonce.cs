using CemacBourseCalc.Domain.Annonces;
using FluentValidation;

namespace CemacBourseCalc.Application.Annonces.Common;

/// <summary>Une image de l'annonce : une nouvelle (Contenu, en base64 dans le JSON) ou une déjà en place (Id).</summary>
public sealed record ImageSaisie(Guid? Id, byte[]? Contenu, string? Legende);

/// <summary>Les champs communs à la création et à la modification : les mêmes règles pour les deux.</summary>
public interface ISaisieAnnonce
{
    CategorieAnnonce Categorie { get; }
    string? Titre { get; }
    string? Texte { get; }
    string? Corps { get; }
    string? TitreEn { get; }
    string? TexteEn { get; }
    string? CorpsEn { get; }
    string? Source { get; }
    string? LienSource { get; }
    Guid? TitreId { get; }
    bool ALaUne { get; }

    /// <summary>Toutes les images voulues, dans l'ordre ; null : rien ne change.</summary>
    IReadOnlyList<ImageSaisie>? Images { get; }

    /// <summary>« Je peux utiliser ces images » : exigé avec une nouvelle image.</summary>
    bool DroitImage { get; }
}

public static class SaisieAnnonce
{
    public const string MessageTitreIntrouvable = "Ce titre n'existe plus.";
    public const string MessageImageIntrouvable = "Une image de l'annonce n'existe plus. Rechargez la page.";

    /// <summary>À appeler après la validation : les champs obligatoires sont remplis.</summary>
    public static ContenuAnnonce Contenu(this ISaisieAnnonce s) =>
        new(s.Categorie, s.Titre!, s.Texte!, s.Corps, s.TitreEn, s.TexteEn, s.CorpsEn, s.Source!, s.LienSource, s.TitreId, s.ALaUne);

    /// <summary>Les images voulues, nouvelles ou déjà en place ; null si l'une de celles en place n'existe plus.</summary>
    public static IReadOnlyList<ImageAnnonce>? Assembler(this IReadOnlyList<ImageSaisie> saisies, Annonce annonce)
    {
        var images = new List<ImageAnnonce>();
        foreach (var s in saisies)
        {
            if (s.Contenu is { } contenu)
            {
                images.Add(new ImageAnnonce(annonce.Id, contenu, s.Legende));
                continue;
            }
            if (annonce.Images.SingleOrDefault(i => i.Id == s.Id) is not { } enPlace) return null;
            enPlace.Legender(s.Legende);
            images.Add(enPlace);
        }
        return images;
    }

    /// <summary>Pour le journal : tout sauf le contenu des images.</summary>
    public static object PourJournal(this Annonce a) => new
    {
        Categorie = a.Categorie.ToString(), a.Titre, a.Texte, a.Corps, a.TitreEn, a.TexteEn, a.CorpsEn, a.Source, a.LienSource, a.TitreId, a.ALaUne,
        Statut = a.Statut.ToString(), Images = a.Images.Select(i => new { i.Id, i.Legende }).ToList()
    };
}

public abstract class SaisieAnnonceValidator<T> : AbstractValidator<T> where T : ISaisieAnnonce
{
    protected SaisieAnnonceValidator()
    {
        RuleFor(c => c.Categorie).IsInEnum().WithMessage("Choisissez le type de l'annonce.");
        RuleFor(c => c.Titre).NotEmpty().WithMessage("Écrivez le titre.")
            .MaximumLength(Annonce.TitreMaximum).WithMessage($"Le titre : {Annonce.TitreMaximum} caractères au plus.");
        RuleFor(c => c.Texte).NotEmpty().WithMessage("Écrivez le texte.")
            .MaximumLength(Annonce.TexteMaximum).WithMessage($"Le texte : {Annonce.TexteMaximum} caractères au plus.");
        RuleFor(c => c.TitreEn).MaximumLength(Annonce.TitreMaximum).WithMessage($"Le titre en anglais : {Annonce.TitreMaximum} caractères au plus.")
            .Must((c, t) => string.IsNullOrWhiteSpace(t) == string.IsNullOrWhiteSpace(c.TexteEn))
            .WithMessage("En anglais, écrivez le titre et le texte, ou aucun des deux.");
        RuleFor(c => c.TexteEn).MaximumLength(Annonce.TexteMaximum).WithMessage($"Le texte en anglais : {Annonce.TexteMaximum} caractères au plus.");
        RuleFor(c => c.Corps).MaximumLength(Annonce.CorpsMaximum).WithMessage($"La suite : {Annonce.CorpsMaximum} caractères au plus.");
        RuleFor(c => c.CorpsEn).MaximumLength(Annonce.CorpsMaximum).WithMessage($"La suite en anglais : {Annonce.CorpsMaximum} caractères au plus.")
            .Must((c, s) => string.IsNullOrWhiteSpace(s) || !string.IsNullOrWhiteSpace(c.TitreEn))
            .WithMessage("En anglais, la suite demande aussi le titre et le texte.");
        RuleFor(c => c.Source).NotEmpty().WithMessage("Écrivez la source : d'où vient l'information.")
            .MaximumLength(Annonce.SourceMaximum).WithMessage($"La source : {Annonce.SourceMaximum} caractères au plus.");
        RuleFor(c => c.LienSource).Must(Annonce.LienValide).When(c => !string.IsNullOrWhiteSpace(c.LienSource))
            .WithMessage("Le lien de la source doit être une adresse complète (https://…).");
        When(c => c.Images is not null, () =>
        {
            RuleFor(c => c.Images!.Count).LessThanOrEqualTo(Annonce.ImagesMaximum).OverridePropertyName("Images")
                .WithMessage($"{Annonce.ImagesMaximum} images au plus.");
            RuleForEach(c => c.Images!).Cascade(CascadeMode.Stop)
                .Must(i => i is not null && i.Id is null != i.Contenu is null).WithMessage("Une image est neuve ou déjà en place, pas les deux.")
                .Must(i => i.Contenu is null || i.Contenu.Length <= ImageAnnonce.TailleMaximum).WithMessage("L'image dépasse 1 Mo.")
                .Must(i => i.Contenu is null || ImageAnnonce.Reconnaitre(i.Contenu) is not null).WithMessage("L'image doit être un JPG, un PNG ou un WebP.")
                .Must(i => i.Legende is null || i.Legende.Trim().Length <= ImageAnnonce.LegendeMaximum).WithMessage($"La légende : {ImageAnnonce.LegendeMaximum} caractères au plus.");
            RuleFor(c => c.Images!).Must(images => images.Where(i => i?.Id is not null).GroupBy(i => i.Id).All(g => g.Count() == 1))
                .OverridePropertyName("Images").WithMessage("La même image est donnée deux fois.");
            RuleFor(c => c.DroitImage).Equal(true).When(c => c.Images!.Any(i => i?.Contenu is not null))
                .WithMessage("Confirmez que vous pouvez utiliser ces images.");
        });
    }
}
