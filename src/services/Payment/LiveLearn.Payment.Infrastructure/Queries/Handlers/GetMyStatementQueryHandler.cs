using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Dto;
using LiveLearn.Payment.Application.Queries;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Queries.Handlers;


// Totals come from the journal lines, never from earnings: the ledger is the source of balances (D8).
// The tutor accounts are liabilities, so their balances are credits (negative) and are negated here.
internal sealed class GetMyStatementQueryHandler(ICurrentUser currentUser, ReadDbContext dbContext) : IQueryHandler<GetMyStatementQuery, StatementDto>
{
    public async Task<Result<StatementDto>> Handle(GetMyStatementQuery request, CancellationToken ct)
    {
        var tutorId = currentUser.UserId;
        var pendingCode = LedgerAccount.TutorPayablePending(tutorId).Code;
        var availableCode = LedgerAccount.TutorPayableAvailable(tutorId).Code;

        // Available is debited only by a transfer, so its debits are what has been paid out.
        var totals = await dbContext.JournalLines
            .Where(e => e.TutorId == tutorId)
            .GroupBy(e => e.Currency)
            .Select(g => new StatementTotalsDto(
                g.Key,
                -g.Sum(e => e.AccountCode == pendingCode ? e.Amount : 0),
                -g.Sum(e => e.AccountCode == availableCode ? e.Amount : 0),
                g.Sum(e => e.AccountCode == availableCode && e.Amount > 0 ? e.Amount : 0)))
            .ToListAsync(ct);

        var earnings = dbContext.Earnings.Where(e => e.TutorId == tutorId);

        var totalCount = await earnings.CountAsync(ct);

        var page = await earnings
            .OrderByDescending(e => e.RefundWindowEndsAt)
            .ThenBy(e => e.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(e => new EarningDto(e.Id, e.OrderId, e.OrderLineId, e.Amount, e.Currency, e.TutorShareRate, e.RefundWindowEndsAt, e.Status))
            .ToListAsync(ct);

        return new StatementDto(totals, new PagedResult<EarningDto>(page, totalCount, request.PageNumber, request.PageSize));
    }
}
