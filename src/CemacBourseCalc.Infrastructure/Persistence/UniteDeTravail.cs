using CemacBourseCalc.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace CemacBourseCalc.Infrastructure.Persistence;

public sealed class UniteDeTravail(CalcDbContext db) : IUniteDeTravail
{
    public Task EnregistrerAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    /// <summary>
    /// Ouvre une transaction ; si une transaction est déjà ouverte (l'enregistrement d'une séance qui crée une
    /// action puis importe ses cours en masse), la nouvelle s'y joint : c'est l'appelant qui valide ou annule le tout.
    /// </summary>
    public async Task<ITransactionEcriture> CommencerTransactionAsync(CancellationToken ct) =>
        db.Database.CurrentTransaction is not null
            ? new TransactionJointe()
            : new TransactionEcriture(await db.Database.BeginTransactionAsync(ct));

    /// <summary>Jointe à la transaction ouverte : ne valide ni n'annule rien, la transaction englobante décide.</summary>
    private sealed class TransactionJointe : ITransactionEcriture
    {
        public Task ValiderAsync(CancellationToken ct) => Task.CompletedTask;
        public Task AnnulerAsync(CancellationToken ct) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    /// <summary>Libérée sans validation (erreur, exception), la transaction EF est annulée par PostgreSQL.</summary>
    private sealed class TransactionEcriture(IDbContextTransaction transaction) : ITransactionEcriture
    {
        public Task ValiderAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public Task AnnulerAsync(CancellationToken ct) => transaction.RollbackAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
