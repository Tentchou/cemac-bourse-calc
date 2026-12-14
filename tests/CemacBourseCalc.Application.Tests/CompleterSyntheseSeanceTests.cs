using CemacBourseCalc.Application.Bulletins.Commands.CompleterSyntheseSeance;
using CemacBourseCalc.Application.Bulletins.Dtos;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Tests;

/// <summary>La synthèse ajoutée après coup à une séance déjà en base (séance du 04/12/2026, bulletin n° 2653).</summary>
public class CompleterSyntheseSeanceTests
{
    private static readonly DateOnly Le04 = new(2026, 12, 4);
    private static readonly SyntheseSeanceDto Synthese = new(1102.05m, -1.88m, 5, 792_000m, 0m);

    private static (CompleterSyntheseSeanceCommandHandler Handler, FaussesSeances Seances) Monter(int cours)
    {
        var base_ = new FausseBase();
        var seances = new FaussesSeances(base_);
        return (new CompleterSyntheseSeanceCommandHandler(new Cours(cours), seances, base_), seances);
    }

    [Fact]
    public async Task La_synthese_est_ajoutee_a_une_seance_qui_a_ses_cours()
    {
        var (handler, seances) = Monter(41);

        var r = await handler.Handle(new CompleterSyntheseSeanceCommand(Le04, 2653, Synthese), default);

        Assert.True(r.Valeur);
        var s = Assert.Single(seances.Seances);
        Assert.Equal((2653, 1102.05m, -1.88m, 5), (s.NumeroBulletin, s.Indice!.Value, s.VariationIndice!.Value, s.NombreTransactions!.Value));
    }

    [Fact]
    public async Task Une_seance_qui_a_deja_sa_synthese_n_est_pas_modifiee()
    {
        var (handler, seances) = Monter(41);
        seances.Seances.Add(new Seance(Le04, 2653, 1102.05m, -1.88m, 5, 792_000m, 0m));

        var r = await handler.Handle(new CompleterSyntheseSeanceCommand(Le04, 9999, new SyntheseSeanceDto(1m, 0m, 0, 0m, 0m)), default);

        Assert.True(r.Reussi);
        Assert.False(r.Valeur);
        Assert.Equal(2653, Assert.Single(seances.Seances).NumeroBulletin);
    }

    [Fact]
    public async Task Sans_cours_en_base_rien_n_est_ajoute()
    {
        var (handler, seances) = Monter(0);

        var r = await handler.Handle(new CompleterSyntheseSeanceCommand(Le04, 2653, Synthese), default);

        Assert.False(r.Reussi);
        Assert.Empty(seances.Seances);
    }

    [Fact]
    public void Les_bornes_de_la_synthese_sont_les_memes_qu_a_l_import()
    {
        var validateur = new CompleterSyntheseSeanceCommandValidator();
        Assert.True(validateur.Validate(new CompleterSyntheseSeanceCommand(Le04, 2653, Synthese)).IsValid);
        Assert.False(validateur.Validate(new CompleterSyntheseSeanceCommand(Le04, 0, Synthese)).IsValid);
        Assert.False(validateur.Validate(new CompleterSyntheseSeanceCommand(Le04, 2653, Synthese with { VariationIndice = -100m })).IsValid);
    }

    private sealed class Cours(int nombre) : IBulletinsLecture
    {
        public Task<IReadOnlyList<TitreReference>> TitresAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<EmetteurReference>> EmetteursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<int> CoursDeLaSeanceAsync(DateOnly dateSeance, CancellationToken ct) => Task.FromResult(nombre);
    }
}
