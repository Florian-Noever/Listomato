using Listomato.Core.Data.Review;

namespace Listomato.Core.Service.ReviewServ;

/// <summary>Looks back on the years of shopping that this device remembers.</summary>
public interface IReviewService
{
    /// <summary>This year and all others with purchases, the latest first.</summary>
    IReadOnlyList<int> Years { get; }

    /// <summary>The year to look back on now, as it is about to end or has just ended; null at any other time and when there is too little to tell.</summary>
    int? FinishedYear { get; }

    YearReview Review(int year);
}
