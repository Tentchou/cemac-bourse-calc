using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Common;

namespace CemacBourseCalc.Application.Bulletins.Interfaces;

/// <summary>Le site de la BVMAC : la liste des bulletins publiés et le téléchargement d'un PDF.</summary>
public interface ISourceBulletins
{
    /// <summary>Les bulletins listés sur la page de la BVMAC, du plus ancien au plus récent.</summary>
    Task<Result<IReadOnlyList<BulletinPublie>>> ListerAsync(CancellationToken ct);

    /// <summary>Le PDF d'un bulletin listé (taille bornée, hôte vérifié).</summary>
    Task<Result<byte[]>> TelechargerAsync(BulletinPublie bulletin, CancellationToken ct);
}

/// <summary>Le dernier passage de la récupération automatique, gardé en mémoire pour l'administration.</summary>
public interface IEtatImportAutomatique
{
    RapportImportAutomatiqueDto? Dernier { get; }
    void Noter(RapportImportAutomatiqueDto rapport);

    /// <summary>Faux si un passage est déjà en cours (heure programmée et bouton en même temps).</summary>
    bool Commencer();
    void Terminer();
}

/// <summary>
/// Les réglages d'un passage : la date du jour à Douala, le nombre de séances au plus, et jusqu'à combien de
/// jours en arrière une séance publiée mais absente de la base est encore rattrapée. MaximumCouponsDifferents :
/// jusqu'à ce nombre de coupons courus différents de notre calcul, la séance est importée et l'écart signalé.
/// </summary>
public interface IReglagesImportAutomatique
{
    DateOnly Aujourdhui();
    int MaximumParPassage { get; }
    int JoursRattrapage { get; }
    int MaximumCouponsDifferents { get; }
}
