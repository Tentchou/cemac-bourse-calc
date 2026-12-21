using System.Text.RegularExpressions;

namespace CemacBourseCalc.Application.Assistant.Common;

/// <summary>Les bornes fixes de Wouri : taille d'une question, de l'historique envoyé, et pages vers lesquelles un lien est permis.</summary>
public static partial class LimitesWouri
{
    public const int QuestionMaximum = 500;
    public const int MessagesHistoriqueMaximum = 6;
    public const int MessageHistoriqueMaximum = 2000;
    public const int LiensMaximum = 3;
    public const int LibelleLienMaximum = 60;

    public const string RoleVisiteur = "visiteur";
    public const string RoleWouri = "wouri";
    public static readonly string[] Langues = ["fr", "en"];

    /// <summary>Un lien de réponse ne mène qu'à une page du site public : jamais ailleurs.</summary>
    public static bool LienPermis(string? chemin) => chemin is not null && PagesPermises().IsMatch(chemin);

    [GeneratedRegex(@"^/(marche|debuter|methodes|titres/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$", RegexOptions.IgnoreCase)]
    private static partial Regex PagesPermises();
}
