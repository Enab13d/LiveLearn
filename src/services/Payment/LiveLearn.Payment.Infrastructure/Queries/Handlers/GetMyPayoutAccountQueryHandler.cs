using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Dto;
using LiveLearn.Payment.Application.Queries;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Enums;
using LiveLearn.Payment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Queries.Handlers;


internal sealed class GetMyPayoutAccountQueryHandler(ICurrentUser currentUser, ReadDbContext dbContext) : IQueryHandler<GetMyPayoutAccountQuery, PayoutAccountDto>
{
    public async Task<Result<PayoutAccountDto>> Handle(GetMyPayoutAccountQuery request, CancellationToken ct)
    {
        var account = await dbContext.PayoutAccounts
            .Where(e => e.TutorId == currentUser.UserId)
            .Select(e => new PayoutAccountDto(e.Status, e.DisplayLabel))
            .SingleOrDefaultAsync(ct);

        // No row yet: the tutor never started onboarding (D3).
        return account ?? new (nameof(PayoutAccountStatus.NotStarted), DisplayLabel: null);
    }
}
