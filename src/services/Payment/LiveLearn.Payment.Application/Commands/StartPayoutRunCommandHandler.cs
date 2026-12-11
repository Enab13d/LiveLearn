using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.Entities;
using LiveLearn.Payment.Domain.Enums;

namespace LiveLearn.Payment.Application.Commands;


// One transaction: the run, its items, the allocated earnings and the staged transfers (or the abort notice)
// commit together. A rerun for the same period finds the run and does nothing; the unique Period backs that
// up. An earning changed meanwhile fails the commit on its xmin, and the job retries on fresh state (D9, D11).
internal sealed class StartPayoutRunCommandHandler(
    IPayoutRunRepository payoutRunRepository,
    IEarningRepository earningRepository,
    IPayoutAccountRepository payoutAccountRepository,
    IPlatformBalanceGateway platformBalanceGateway,
    ILedgerReader ledgerReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<StartPayoutRunCommand>
{
    public async Task<Result> Handle(StartPayoutRunCommand request, CancellationToken ct)
    {
        if (await payoutRunRepository.GetByPeriodAsync(request.Period, ct) is not null)
            return Result.Success();

        var available = (await earningRepository.FindAsync(e => e.Status == EarningStatus.Available, ct)).ToList();

        // Tutors whose account can't receive transfers are skipped; their earnings stay Available and roll
        // over to the next run (D11).
        var tutorIds = available.Select(e => e.TutorId).Distinct().ToList();
        var readyTutorIds = (await payoutAccountRepository.FindAsync(
                a => tutorIds.Contains(a.TutorId) && a.Status == PayoutAccountStatus.Ready, ct))
            .Select(a => a.TutorId)
            .ToHashSet();

        var payable = available.Where(e => readyTutorIds.Contains(e.TutorId)).ToList();

        // A read only; Stripe write calls never run inside a command's transaction (D14).
        var balance = await platformBalanceGateway.GetBalanceAsync(ct);

        var run = PayoutRun.Create(
            request.Period,
            payable.Select(e => new PayoutRunEarning(e.TutorId, e.OrderLineId, e.Amount)).ToList(),
            balance.Available,
            timeProvider.GetUtcNow());

        // Items exist only for a Started run, one per tutor.
        var itemIdByTutor = run.Items.ToDictionary(i => i.TutorId, i => i.Id);
        foreach (var earning in payable.Where(e => itemIdByTutor.ContainsKey(e.TutorId)))
            earning.Allocate(itemIdByTutor[earning.TutorId]);

        // A run without payable earnings is Completed at once, and the month's commission is still due (D4).
        if (run.Status == PayoutRunStatus.Completed)
        {
            var freeCash = await ledgerReader.GetPlatformFreeCashAsync(ct);

            var payout = run.SetPlatformPayoutAmount(freeCash, balance.Available);
            if (!payout.IsSuccess)
                return payout;
        }

        await payoutRunRepository.AddAsync(run, ct);
        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
