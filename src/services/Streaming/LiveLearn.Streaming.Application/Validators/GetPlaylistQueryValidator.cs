using FluentValidation;
using LiveLearn.Streaming.Application.Queries;

namespace LiveLearn.Streaming.Application.Validators;


public sealed class GetPlaylistQueryValidator : AbstractValidator<GetPlaylistQuery>
{
    public GetPlaylistQueryValidator()
    {
        RuleFor(x => x.VideoId).NotEmpty();
        // The rendition becomes part of an object key, so it must stay a single path segment.
        RuleFor(x => x.Rendition).Matches("^[a-z0-9]+$").When(x => x.Rendition is not null);
        RuleFor(x => x.WatchTicket).NotEmpty();
    }
}
