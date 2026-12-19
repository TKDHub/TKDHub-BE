using Dojo.Application.Dtos.Finance;
using Dojo.Domain.Entities;

namespace Dojo.Application.Mappings.Finance;

public static class ExpenseMappings
{
    public static ExpenseDto ToDto(this Expense expense, string currency)
        => new()
        {
            Id             = expense.Id,
            BranchId       = expense.BranchId,
            Date           = expense.Date,
            Category       = expense.Category.ToString(),
            OwnerOnly      = expense.OwnerOnly,
            Amount         = expense.Amount,
            Currency       = currency,
            Method         = expense.Method.ToString(),
            PaidTo         = expense.PaidTo,
            Note           = expense.Note,
            PhotoUrl       = expense.PhotoUrl,
            Status         = expense.Status.ToString(),
            VoidedOn       = expense.VoidedOn,
            VoidedBy       = expense.VoidedByName ?? expense.VoidedByEmail,
            VoidReason     = expense.VoidReason,
            VoidNote       = expense.VoidNote,
            EnteredBy      = string.IsNullOrWhiteSpace(expense.CreatedByName) ? expense.CreatedByEmail : expense.CreatedByName,
            EnteredByEmail = expense.CreatedByEmail,
            CreatedOn      = expense.CreatedOn
        };
}
