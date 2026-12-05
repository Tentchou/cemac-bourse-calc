using CemacBourseCalc.Application.Administration.Commands.CreerAdministrateur;
using CemacBourseCalc.Application.Administration.Commands.OuvrirSession;
using CemacBourseCalc.Application.Administration.Commands.ReinitialiserMotDePasse;
using CemacBourseCalc.Application.Administration.Common;
using CemacBourseCalc.Domain.Communs;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace CemacBourseCalc.Application.Tests;

public class ReinitialisationMotDePasseTests
{
    private const string Ancien = "une phrase de passe assez longue";
    private const string Nouveau = "un tout autre mot de passe long";

    private static async Task<(ISender Mediator, FausseBase Base)> AvecUnCompte()
    {
        var (services, base_) = Montage.Creer(administrateurConnecte: null);
        var mediator = services.GetRequiredService<ISender>();
        Assert.True((await mediator.Send(new CreerAdministrateurCommand("romeo@exemple.cm", "Roméo", Ancien, RoleAdministrateur.Admin))).Reussi);
        return (mediator, base_);
    }

    [Fact]
    public async Task Le_nouveau_mot_de_passe_remplace_l_ancien()
    {
        var (mediator, base_) = await AvecUnCompte();

        var r = await mediator.Send(new ReinitialiserMotDePasseCommand(" Romeo@Exemple.cm ", Nouveau));

        Assert.True(r.Reussi);
        Assert.DoesNotContain(Nouveau, Assert.Single(base_.Administrateurs).MotDePasseHash);
        Assert.False((await mediator.Send(new OuvrirSessionCommand("romeo@exemple.cm", Ancien))).Reussi);
        Assert.True((await mediator.Send(new OuvrirSessionCommand("romeo@exemple.cm", Nouveau))).Reussi);
        Assert.Contains(base_.Journal, j => j.Action == Journal.ReinitialisationMotDePasse);
    }

    [Fact]
    public async Task Les_sessions_ouvertes_sont_fermees()
    {
        var (mediator, base_) = await AvecUnCompte();
        await mediator.Send(new OuvrirSessionCommand("romeo@exemple.cm", Ancien));
        await mediator.Send(new OuvrirSessionCommand("romeo@exemple.cm", Ancien));

        var r = await mediator.Send(new ReinitialiserMotDePasseCommand("romeo@exemple.cm", Nouveau));

        Assert.True(r.Reussi);
        Assert.All(base_.Sessions, s => Assert.NotNull(s.RevoqueLe));
        Assert.Contains("2 session(s) fermée(s)", r.Message);
    }

    [Fact]
    public async Task Un_e_mail_inconnu_ne_change_rien()
    {
        var (mediator, base_) = await AvecUnCompte();
        var hash = Assert.Single(base_.Administrateurs).MotDePasseHash;

        var r = await mediator.Send(new ReinitialiserMotDePasseCommand("personne@exemple.cm", Nouveau));

        Assert.False(r.Reussi);
        Assert.Equal(hash, Assert.Single(base_.Administrateurs).MotDePasseHash);
    }

    [Fact]
    public async Task Un_mot_de_passe_trop_court_est_refuse()
    {
        var (mediator, _) = await AvecUnCompte();
        await Assert.ThrowsAsync<ValidationException>(() => mediator.Send(new ReinitialiserMotDePasseCommand("romeo@exemple.cm", "court")));
    }

    [Fact]
    public void Le_mot_de_passe_n_apparait_pas_dans_les_journaux_techniques()
    {
        Assert.DoesNotContain(Nouveau, new ReinitialiserMotDePasseCommand("romeo@exemple.cm", Nouveau).ToString());
    }
}
