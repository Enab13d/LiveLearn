namespace LiveLearn.Payment.Domain.Common;

// A line price split between tutor and platform (D5). Only the tutor share is rounded (ToEven, to the
// currency's precision); the platform takes the remainder, so the two always add up to the price.
public sealed record RevenueSplit(Money TutorShare, Money PlatformShare)
{
    public static RevenueSplit For(Money price, decimal tutorShareRate)
    {
        var tutorShare = (price * tutorShareRate).Round();

        return new RevenueSplit(tutorShare, price - tutorShare);
    }
}
