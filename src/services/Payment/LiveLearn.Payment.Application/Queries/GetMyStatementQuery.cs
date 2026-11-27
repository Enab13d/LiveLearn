using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Dto;

namespace LiveLearn.Payment.Application.Queries;


// The caller's own statement as a tutor: ledger totals and their earnings, newest first (D8).
public sealed record GetMyStatementQuery(int PageNumber, int PageSize) : IQuery<StatementDto>;
