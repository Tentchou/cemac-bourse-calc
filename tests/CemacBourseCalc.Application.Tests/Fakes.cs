using CemacBourseCalc.Application.Fractionnements.Interfaces;
using Fractionnement = CemacBourseCalc.Domain.Titres.Fractionnement;
using CemacBourseCalc.Application.Bulletins.Interfaces;
using CemacBourseCalc.Application.Administration.Interfaces;
using CemacBourseCalc.Application.Common.Interfaces;
using CemacBourseCalc.Application.Place.Interfaces;
using CemacBourseCalc.Domain.Administration;
using CemacBourseCalc.Domain.Place;

namespace CemacBourseCalc.Application.Tests;

/// <summary>Une base en mémoire minimale : ce qui est ajouté n'est « en base » qu'après EnregistrerAsync, et disparaît si la transaction est annulée.</summary>
internal sealed class FausseBase : IUniteDeTravail
{
    private readonly List<Action> _enAttente = [];
    private readonly List<Action> _annulations = [];

    public HashSet<DateOnly> JoursEnregistres { get; } = [];
    public List<Administrateur> Administrateurs { get; } = [];
    public List<JetonSession> Sessions { get; } = [];
    public List<(Guid Auteur, string Action, string Entite, string EntiteId)> Journal { get; } = [];

    public bool TransactionValidee { get; private set; }
    public bool TransactionAnnulee { get; private set; }
    private bool _enTransaction;

    public void Plus_tard(Action enregistrer, Action annuler)
    {
        _enAttente.Add(enregistrer);
        _annulations.Add(annuler);
    }

    public Task EnregistrerAsync(CancellationToken ct)
    {
        foreach (var a in _enAttente) a();
        _enAttente.Clear();
        if (!_enTransaction) _annulations.Clear();
        return Task.CompletedTask;
    }

    /// <summary>Comme la vraie base : une transaction ouverte dans une autre s'y joint (c'est l'englobante qui décide).</summary>
    public Task<ITransactionEcriture> CommencerTransactionAsync(CancellationToken ct)
    {
        if (_enTransaction) return Task.FromResult<ITransactionEcriture>(new Jointe());
        _enTransaction = true;
        return Task.FromResult<ITransactionEcriture>(new Transaction(this));
    }

    private sealed class Jointe : ITransactionEcriture
    {
        public Task ValiderAsync(CancellationToken ct) => Task.CompletedTask;
        public Task AnnulerAsync(CancellationToken ct) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class Transaction(FausseBase base_) : ITransactionEcriture
    {
        public Task ValiderAsync(CancellationToken ct)
        {
            base_.TransactionValidee = true;
            base_._annulations.Clear();
            base_._enTransaction = false;
            return Task.CompletedTask;
        }

        public Task AnnulerAsync(CancellationToken ct)
        {
            base_.TransactionAnnulee = true;
            foreach (var a in base_._annulations) a();
            base_._annulations.Clear();
            base_._enTransaction = false;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

/// <summary>La synthèse des séances (table seance), enregistrée par l'unité de travail.</summary>
/// <summary>Les divisions « en base » ; Cours : les séances déjà enregistrées pour l'action.</summary>
internal sealed class FauxFractionnements : IFractionnementsEcriture
{
    public List<Fractionnement> Toutes { get; } = [];
    public HashSet<DateOnly> Cours { get; init; } = [];

    public Task<Fractionnement?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Toutes.SingleOrDefault(f => f.Id == id));
    public Task<Fractionnement?> EnAttenteAsync(Guid titreId, CancellationToken ct) => Task.FromResult(Toutes.SingleOrDefault(f => f.TitreId == titreId && f.AppliqueLe is null));
    public Task<bool> DejaDiviseeAsync(Guid titreId, CancellationToken ct) => Task.FromResult(Toutes.Any(f => f.TitreId == titreId && f.AppliqueLe is not null));
    public Task<bool> CoursDepuisAsync(Guid titreId, DateOnly date, CancellationToken ct) => Task.FromResult(Cours.Any(d => d >= date));
    public void Ajouter(Fractionnement fractionnement) => Toutes.Add(fractionnement);
    public void Supprimer(Fractionnement fractionnement) => Toutes.Remove(fractionnement);
}

internal sealed class FaussesSeances(FausseBase base_) : ISeancesEcriture
{
    public List<Seance> Seances { get; } = [];
    public Task<Seance?> TrouverAsync(DateOnly dateSeance, CancellationToken ct) => Task.FromResult(Seances.SingleOrDefault(s => s.DateSeance == dateSeance));
    public void Ajouter(Seance seance) => base_.Plus_tard(() => Seances.Add(seance), () => Seances.Remove(seance));
}

internal sealed class FauxJoursNonOuvres(FausseBase base_) : IJoursNonOuvresEcriture
{
    public Task<bool> ExisteAsync(DateOnly date, CancellationToken ct) => Task.FromResult(base_.JoursEnregistres.Contains(date));

    public void Ajouter(JourNonOuvre jour) =>
        base_.Plus_tard(() => base_.JoursEnregistres.Add(jour.Date), () => base_.JoursEnregistres.Remove(jour.Date));
}

internal sealed class FauxJournal(FausseBase base_) : IJournalAdmin
{
    public void Noter(Guid auteurId, string action, string entite, string entiteId, object? avant = null, object? apres = null)
    {
        var ligne = (auteurId, action, entite, entiteId);
        base_.Plus_tard(() => base_.Journal.Add(ligne), () => base_.Journal.Remove(ligne));
    }
}

internal sealed class FauxAdministrateurs(FausseBase base_) : IAdministrateursEcriture
{
    public Task<Administrateur?> ParEmailAsync(string emailMinuscules, CancellationToken ct) =>
        Task.FromResult(base_.Administrateurs.SingleOrDefault(a => a.Email == emailMinuscules));

    public Task<bool> EmailExisteAsync(string emailMinuscules, CancellationToken ct) =>
        Task.FromResult(base_.Administrateurs.Any(a => a.Email == emailMinuscules));

    public void Ajouter(Administrateur administrateur) =>
        base_.Plus_tard(() => base_.Administrateurs.Add(administrateur), () => base_.Administrateurs.Remove(administrateur));

    public Task<JetonSession?> SessionParEmpreinteAsync(string empreinte, CancellationToken ct) =>
        Task.FromResult(base_.Sessions.SingleOrDefault(s => s.JetonHash == empreinte));

    public void AjouterSession(JetonSession session) =>
        base_.Plus_tard(() => base_.Sessions.Add(session), () => base_.Sessions.Remove(session));

    public Task<IReadOnlyList<JetonSession>> SessionsOuvertesAsync(Guid administrateurId, DateTimeOffset maintenant, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<JetonSession>>(base_.Sessions.Where(s => s.AdministrateurId == administrateurId && s.EstValide(maintenant)).ToList());
}

internal sealed class FauxAdministrateurCourant(Guid? id) : IAdministrateurCourant
{
    public Guid? Id { get; } = id;
}
