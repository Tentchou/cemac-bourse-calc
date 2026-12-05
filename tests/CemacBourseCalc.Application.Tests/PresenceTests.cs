using CemacBourseCalc.Application.Presence.Commands.SignalerPresence;
using CemacBourseCalc.Application.Presence.Interfaces;
using CemacBourseCalc.Infrastructure.Presence;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CemacBourseCalc.Application.Tests;

public class PresenceTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private static RegistrePresenceMemoire Registre(int fenetre = 120, int capacite = 10_000) =>
        new(Options.Create(new OptionsPresence { FenetreSecondes = fenetre, Capacite = capacite }));

    [Fact]
    public void Un_meme_onglet_ne_compte_qu_une_fois()
    {
        var r = Registre();
        var a = Guid.NewGuid();
        Assert.Equal(1, r.Signaler(a, T0));
        Assert.Equal(1, r.Signaler(a, T0.AddSeconds(60)));
        Assert.Equal(2, r.Signaler(Guid.NewGuid(), T0.AddSeconds(61)));
    }

    [Fact]
    public void Un_onglet_silencieux_depuis_la_fenetre_est_oublie()
    {
        var r = Registre(fenetre: 120);
        r.Signaler(Guid.NewGuid(), T0);
        var b = Guid.NewGuid();
        Assert.Equal(2, r.Signaler(b, T0.AddSeconds(119)));
        Assert.Equal(1, r.Signaler(b, T0.AddSeconds(120)));
    }

    [Fact]
    public void La_memoire_reste_bornee_mais_les_onglets_suivis_gardent_leur_place()
    {
        var r = Registre(capacite: 2);
        var a = Guid.NewGuid();
        r.Signaler(a, T0);
        r.Signaler(Guid.NewGuid(), T0);
        Assert.Equal(2, r.Signaler(Guid.NewGuid(), T0)); // plein : le nouveau n'entre pas
        Assert.Equal(2, r.Signaler(a, T0.AddSeconds(30))); // déjà suivi : toujours compté
    }

    [Fact]
    public async Task La_commande_rend_le_compte_du_moment()
    {
        var (services, _) = Montage.Creer(null, (s, _) => s.AddSingleton<IRegistrePresence>(Registre()));
        var mediator = services.GetRequiredService<ISender>();

        await mediator.Send(new SignalerPresenceCommand(Guid.NewGuid()));
        var r = await mediator.Send(new SignalerPresenceCommand(Guid.NewGuid()));

        Assert.Equal(2, r.EnLigne);
    }

    [Fact]
    public async Task Un_identifiant_vide_est_refuse()
    {
        var (services, _) = Montage.Creer(null, (s, _) => s.AddSingleton<IRegistrePresence>(Registre()));
        await Assert.ThrowsAsync<ValidationException>(() => services.GetRequiredService<ISender>().Send(new SignalerPresenceCommand(Guid.Empty)));
    }
}
