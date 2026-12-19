using Dojo.Application.Dtos.Students;
using Dojo.Application.Dtos.SubscriptionPlans;
using Dojo.Application.Mappings.Students;
using Dojo.Application.Models.SubscriptionPlan;
using Dojo.Domain.Entities;
using Shared.Domain.Enums;

namespace Dojo.Application.Mappings.SubscriptionPlans;

public static class SubscriptionPlanMappings
{
    public static List<SubscriptionPlanDto> ToListDtos(this IEnumerable<SubscriptionPlan> plans, string currency)
        => plans.Select(p => p.ToDto(currency)).ToList();

    public static SubscriptionPlanDto ToDto(this SubscriptionPlan plan, string currency, List<StudentDto>? students = null)
        => new()
        {
            Id               = plan.Id,
            TenantId         = plan.TenantId,
            BranchId         = plan.BranchId,
            Name             = plan.Name,
            Description      = plan.Description,
            DurationMonths   = plan.DurationMonths,
            Price            = plan.Price,
            SessionsPerWeek  = plan.SessionsPerWeek,
            Currency         = currency,
            Status           = ((EntityStatusEnum)plan.StatusId).ToString(),
            CopiedFromPlanId = plan.CopiedFromPlanId,
            FirstSoldAt      = plan.FirstSoldAt,
            CreatedOn        = plan.CreatedOn,
            ModifiedOn       = plan.ModifiedOn,
            Students         = students
        };

    public static SubscriptionPlan ToEntity(this SubscriptionPlanModel model, Guid branchId, Guid tenantId)
        => new()
        {
            BranchId        = branchId,
            TenantId        = tenantId,
            Name            = model.Name.Trim(),
            Description     = model.Description?.Trim(),
            DurationMonths  = model.DurationMonths,
            Price           = model.Price,
            SessionsPerWeek = model.SessionsPerWeek,
            StatusId        = (short)EntityStatusEnum.Active,
            CreatedOn       = DateTimeOffset.UtcNow,
            CreatedByEmail  = model.CreatedByEmail,
            CreatedByName   = model.CreatedByName
        };

    /// <summary>
    /// An independent copy of <paramref name="source"/> in <paramref name="branchId"/>. Every copy shares the first plan
    /// of its line as <c>CopiedFromPlanId</c>, so a later version can offer "update the same plan in other branches too".
    /// </summary>
    public static SubscriptionPlan CopyTo(this SubscriptionPlan source, Guid branchId, string actorEmail, string actorName)
        => new()
        {
            BranchId         = branchId,
            TenantId         = source.TenantId,
            Name             = source.Name,
            Description      = source.Description,
            DurationMonths   = source.DurationMonths,
            Price            = source.Price,
            SessionsPerWeek  = source.SessionsPerWeek,
            CopiedFromPlanId = source.CopiedFromPlanId ?? source.Id,
            StatusId         = (short)EntityStatusEnum.Active,
            CreatedOn        = DateTimeOffset.UtcNow,
            CreatedByEmail   = actorEmail,
            CreatedByName    = actorName
        };

    public static SubscriptionPlan ApplyUpdate(this SubscriptionPlan plan, SubscriptionPlanModel model)
    {
        plan.Name            = model.Name.Trim();
        plan.Description     = model.Description?.Trim();
        plan.DurationMonths  = model.DurationMonths;
        plan.Price           = model.Price;
        plan.SessionsPerWeek = model.SessionsPerWeek;
        plan.ModifiedOn      = DateTimeOffset.UtcNow;
        plan.ModifiedByEmail = model.ModifiedByEmail;
        plan.ModifiedByName  = model.ModifiedByName;
        return plan;
    }
}
