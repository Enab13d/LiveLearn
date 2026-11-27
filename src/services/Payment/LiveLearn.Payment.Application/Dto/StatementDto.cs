using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Dto;


// Totals per currency, derived from the ledger; empty until the first sale (D8).
public sealed record StatementDto(IReadOnlyList<StatementTotalsDto> Totals, PagedResult<EarningDto> Earnings);
