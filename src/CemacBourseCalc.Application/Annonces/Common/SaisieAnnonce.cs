using CemacBourseCalc.Domain.Annonces;
using FluentValidation;

namespace CemacBourseCalc.Application.Annonces.Common;

/// <summary>Les champs communs à la création et à la modification : les mêmes règles pour les deux.</summary>
public interface ISaisieAnnonce
{
    CategorieAnnonce Categorie { get; }
    string? Titre { get; }
    string? Texte { get; }
    string? TitreEn { get; }
    string? TexteEn { get; }
    string? Source { get; }
    string? LienSource { get; }
    bool ALaUne { get; }

    /// <summary>L'image choisie (en base64 dans le JSON), ou null.</summary>
    byte[]? Image { get; }

    /// <summary>« Je peux utiliser cette image » : exigé avec une nouvelle image.</summary>
    bool DroitImage { get; }
}

public static class SaisieAnnonce
{
    /// <summary>À appeler après la validation : les champs obligatoires sont remplis.</summary>
    public static ContenuAnnonce Contenu(this ISaisieAnnonce s) =>
        new(s.Categorie, s.Titre!, s.Texte!, s.TitreEn, s.TexteEn, s.Source!, s.LienSource, s.ALaUne);

    /// <summary>Pour le journal : tout sauf le contenu de l'image.</summary>
    public static object PourJournal(this Annonce a) => new
    {
        Categorie = a.Categorie.ToString(), a.Titre, a.Texte, a.TitreEn, a.TexteEn, a.Source, a.LienSource, a.ALaUne,
        Statut = a.Statut.ToString(), ImageId = a.Image?.Id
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
        RuleFor(c => c.Source).NotEmpty().WithMessage("Écrivez la source : d'où vient l'information.")
            .MaximumLength(Annonce.SourceMaximum).WithMessage($"La source : {Annonce.SourceMaximum} caractères au plus.");
        RuleFor(c => c.LienSource).Must(Annonce.LienValide).When(c => !string.IsNullOrWhiteSpace(c.LienSource))
            .WithMessage("Le lien de la source doit être une adresse complète (https://…).");
        When(c => c.Image is not null, () =>
        {
            RuleFor(c => c.Image!).Cascade(CascadeMode.Stop)
                .Must(i => i.Length <= ImageAnnonce.TailleMaximum).WithMessage("L'image dépasse 1 Mo.")
                .Must(i => ImageAnnonce.Reconnaitre(i) is not null).WithMessage("L'image doit être un JPG, un PNG ou un WebP.");
            RuleFor(c => c.DroitImage).Equal(true).WithMessage("Confirmez que vous pouvez utiliser cette image.");
        });
    }
}
