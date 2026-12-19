using Dojo.Application.Dtos.Checkout;
using Dojo.Application.Services.Checkout;
using Dojo.Domain.Enums;

namespace Dojo.Application.Mappings.Checkout;

public static class CheckoutMappings
{
    public static CheckoutQuoteDto ToDto(this CheckoutPlan plan)
        => new()
        {
            Currency = plan.Settings.Currency,
            Total    = plan.Quote.Total,
            IsValid  = plan.Quote.IsValid,
            Lines    = plan.Lines.Select(l =>
            {
                var q = l.Quote;
                var discount = q.Line.Discount;

                return new CheckoutLineQuoteDto
                {
                    StudentId          = l.Student.Id,
                    StudentName        = l.Student.FullName,
                    PlanId             = l.Plan.Id,
                    PlanName           = l.Plan.Name,
                    DurationMonths     = l.Plan.DurationMonths,
                    SessionsPerWeek    = l.Plan.SessionsPerWeek,
                    PlanPrice          = q.PlanPrice,
                    StartDate          = q.Line.StartDate,
                    EndDate            = q.EndDate,
                    PreviousEndDate    = l.PreviousEnd,
                    Kind               = q.Kind.ToString(),
                    SuggestedStartDate = l.SuggestedStart,
                    StartDateFirst     = l.RangeFirst,
                    StartDateLast      = l.RangeLast,
                    FamilyEligible     = q.FamilyEligible,
                    Discount           = discount is null ? null : new CheckoutDiscountDto
                    {
                        ReasonId   = discount.ReasonId == Guid.Empty ? null : discount.ReasonId,
                        ReasonName = discount.ReasonName,
                        Type       = discount.Type.ToString(),
                        Value      = discount.Value,
                        Amount     = q.DiscountAmount,
                        Note       = discount.Note
                    },
                    DiscountLimit   = q.DiscountLimit,
                    BusMonthlyFee   = q.Line.BusMonthlyFee,
                    BusMonths       = q.BusMonths,
                    BusAmount       = q.BusAmount,
                    RegistrationFee = q.RegistrationFee,
                    PlanFee         = q.PlanFee,
                    Total           = q.Total,
                    Issues          = q.Issues.Select(i => i.ToString()).OrderBy(i => i).ToList()
                };
            }).ToList()
        };
}
