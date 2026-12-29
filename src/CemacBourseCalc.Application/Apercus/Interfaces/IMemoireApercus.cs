namespace CemacBourseCalc.Application.Apercus.Interfaces;

/// <summary>Les dernières images dessinées, gardées en mémoire (en nombre limité) : un lien partagé dans un groupe est lu bien des fois.</summary>
public interface IMemoireApercus
{
    /// <summary>L'image de cette version ; dessinée si besoin, une seule à la fois.</summary>
    Task<byte[]> LireOuDessinerAsync(string version, Func<Task<byte[]>> dessiner, CancellationToken ct);
}
