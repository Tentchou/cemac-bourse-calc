using CemacBourseCalc.Application.Calculs.Dtos;
using CemacBourseCalc.Application.Calculs.Interfaces;
using CemacBourseCalc.Domain.Calculs;
using CemacBourseCalc.Domain.Communs;
using Dapper;
using Npgsql;

namespace CemacBourseCalc.Infrastructure.Lecture;

/// <summary>
/// Lecture du calendrier des paiements avec Dapper : toutes les obligations cotées en une requête
/// (quelques dizaines de lignes, sans paramètre venant du visiteur).
/// </summary>
public sealed class CalendrierLecture(NpgsqlDataSource source) : ILectureCalendrier
{
    // Un titre radié n'a plus de fiche publique : il n'apparaît pas non plus dans le calendrier.
    private const string SqlObligations = $"""
        SELECT t.id                  AS TitreId,
               e.pays_code           AS Pays,
               t.nom                 AS Nom,
               t.nominal             AS Nominal,
               o.taux_facial         AS TauxFacial,
               o.periodicite         AS Periodicite,
               o.date_jouissance     AS DateJouissance,
               o.date_premier_coupon AS DatePremierCoupon,
               o.date_echeance       AS DateEcheance,
               o.mode_remboursement  AS ModeRemboursement,
               o.differe_echeances   AS DiffereEcheances,
               o.code_convention     AS CodeConvention
        FROM titre t
        JOIN obligation o ON o.titre_id = t.id
        JOIN emetteur e ON e.id = t.emetteur_id
        WHERE t.statut <> '{nameof(StatutTitre.Radie)}' AND t.nominal IS NOT NULL
        """;

    public async Task<IReadOnlyList<ObligationCalendrierLecture>> ObligationsAsync(CancellationToken ct)
    {
        await using var connexion = await source.OpenConnectionAsync(ct);
        var lignes = await connexion.QueryAsync<Ligne>(new CommandDefinition(SqlObligations, cancellationToken: ct));

        return lignes.Select(l => new ObligationCalendrierLecture(l.TitreId, l.Pays, new CaracteristiquesObligation(
            l.Nom, l.Nominal, l.TauxFacial,
            Enum.Parse<Periodicite>(l.Periodicite),
            DateOnly.FromDateTime(l.DateJouissance),
            l.DatePremierCoupon is { } p ? DateOnly.FromDateTime(p) : null,
            DateOnly.FromDateTime(l.DateEcheance),
            Enum.Parse<ModeRemboursement>(l.ModeRemboursement),
            l.DiffereEcheances,
            l.CodeConvention))).ToList();
    }

    private sealed class Ligne
    {
        public Guid TitreId { get; init; }
        public string Pays { get; init; } = null!;
        public string Nom { get; init; } = null!;
        public decimal Nominal { get; init; }
        public decimal TauxFacial { get; init; }
        public string Periodicite { get; init; } = null!;
        public DateTime DateJouissance { get; init; }
        public DateTime? DatePremierCoupon { get; init; }
        public DateTime DateEcheance { get; init; }
        public string ModeRemboursement { get; init; } = null!;
        public int DiffereEcheances { get; init; }
        public string CodeConvention { get; init; } = null!;
    }
}
