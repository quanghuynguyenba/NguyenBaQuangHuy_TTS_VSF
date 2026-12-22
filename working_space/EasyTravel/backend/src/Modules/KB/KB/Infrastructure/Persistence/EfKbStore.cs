using KB.Application.Import;
using KB.Domain.Places;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace KB.Infrastructure.Persistence;

public sealed class EfKbStore(KbDbContext dbContext) : IKbStore
{
    public async Task<IReadOnlyList<Place>> GetAllPlacesAsync(CancellationToken ct) =>
        await dbContext.Places.ToListAsync(ct);

    public async Task<IReadOnlyList<Narration>> GetAllNarrationsAsync(CancellationToken ct) =>
        await dbContext.Narrations.ToListAsync(ct);

    public void Add(Place place) => dbContext.Places.Add(place);

    public void Add(Narration narration) => dbContext.Narrations.Add(narration);

    public async Task<IKbTransaction> BeginTransactionAsync(CancellationToken ct)
    {
        var tx = await dbContext.Database.BeginTransactionAsync(ct);
        return new EfKbTransaction(tx);
    }

    public Task SaveChangesAsync(CancellationToken ct) => dbContext.SaveChangesAsync(ct);

    private sealed class EfKbTransaction(IDbContextTransaction inner) : IKbTransaction
    {
        public Task CommitAsync(CancellationToken ct) => inner.CommitAsync(ct);

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
