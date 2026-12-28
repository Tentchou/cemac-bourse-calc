namespace CemacBourseCalc.Application.Tests;

/// <summary>
/// Les vrais bulletins de la BVMAC servent aux tests mais ne sont pas dans le dépôt : ils se téléchargent sur
/// www.bvm-ac.org et se rangent dans donnees/bvmac (dossiers ci-dessous).
/// </summary>
internal static class BulletinsDeTest
{
    public const string Bulletin2643 = "donnees/bvmac/2026-11-20_BOC-2643/BOC-20261120.pdf";
    public const string Bulletin2658 = "donnees/bvmac/2026-12-11_BOC-2658/BOC-20261211.pdf";

    public static string Racine()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "CemacBourseCalc.slnx"))) dossier = dossier.Parent;
        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable.");
    }

    public static bool Present(string bulletin) => File.Exists(Path.Combine(Racine(), bulletin));

    public static byte[] Lire(string bulletin) => File.ReadAllBytes(Path.Combine(Racine(), bulletin));
}

/// <summary>Un test sur un vrai bulletin : ignoré, avec la raison, quand le PDF n'est pas sur ce poste.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class FactSurBulletinAttribute : FactAttribute
{
    public FactSurBulletinAttribute(string bulletin)
    {
        if (!BulletinsDeTest.Present(bulletin)) Skip = $"Bulletin absent, à télécharger sur www.bvm-ac.org : {bulletin}";
    }
}
