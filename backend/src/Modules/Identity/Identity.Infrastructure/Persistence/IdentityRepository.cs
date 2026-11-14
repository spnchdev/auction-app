using BuildingBlocks.Contracts;
using Identity.Application.Abstractions;
using Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence;

internal sealed class IdentityRepository : IIdentityRepository
{
    private readonly IdentityDbContext _db;

    public IdentityRepository(IdentityDbContext db)
    {
        _db = db;
    }

    public Task<User?> GetUserByIdAsync(Guid userId, CancellationToken ct = default)
        => _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);

    public Task<User?> GetUserByEmailAsync(string email, CancellationToken ct = default)
        => _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
        => _db.Users.AnyAsync(u => u.Email == email, ct);

    public async Task AddUserAsync(User user, CancellationToken ct = default)
        => await _db.Users.AddAsync(user, ct);

    public async Task AddWalletTransactionAsync(WalletTransaction transaction, CancellationToken ct = default)
        => await _db.WalletTransactions.AddAsync(transaction, ct);

    public async Task<PagedResult<WalletTransaction>> GetWalletTransactionsAsync(
        Guid userId,
        int page,
        int pageSize,
        DateTimeOffset now,
        CancellationToken ct = default)
    {
        var query = _db.WalletTransactions
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<WalletTransaction>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            ServerTimeUtc = now
        };
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
