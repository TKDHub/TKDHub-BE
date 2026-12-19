using Dojo.API.Filters;
using Dojo.Application.Commands.Finance;
using Dojo.Application.Dtos.Finance;
using Dojo.Application.Dtos.Invoices;
using Dojo.Application.Models.Finance;
using Dojo.Application.Queries.Finance;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain.Pagination;

namespace Dojo.API.Controllers;

/// <summary>
/// The Money tab (docs §10): invoices, payments (receipts), expenses and the summary cards. Owner and manager can use all
/// of it; voiding an invoice or a receipt, and salaries, are the owner's.
/// </summary>
[Authorize]
[Route("api/finance")]
public class FinanceController(ISender sender) : BaseApiController
{
    // ── Summary ─────────────────────────────────────────────────────────────────────────────────────
    [HttpGet("summary")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(FinanceSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetFinanceSummaryQuery(), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    // ── Invoices ────────────────────────────────────────────────────────────────────────────────────
    [HttpPost("invoices/search")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(PagedResult<InvoiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchInvoices([FromBody] PagedRequest request, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetAllInvoicesQuery(request), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    [HttpGet("invoices/{id:guid}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInvoiceById(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetInvoiceByIdQuery(id), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Finds an invoice by its number, e.g. <c>DTA-2026-00042</c>.</summary>
    [HttpGet("invoices/by-number/{number}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInvoiceByNumber(string number, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetInvoiceByNumberQuery(number), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>
    /// Voids an invoice. Owner only; only when no valid receipt is on it, and each child's subscription on it is their
    /// latest. Reasons: mistake, wrongPlan, changedMind, other.
    /// </summary>
    [HttpPost("invoices/{id:guid}/void")]
    [RequireSuperAdmin]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VoidInvoice(Guid id, [FromBody] VoidModel model, CancellationToken cancellationToken = default)
    {
        model = model with { Id = id, VoidedByEmail = GetUserEmailFromClaims(), VoidedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new VoidInvoiceCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    // ── Payments ────────────────────────────────────────────────────────────────────────────────────
    [HttpPost("payments/search")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(PagedResult<PaymentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchPayments([FromBody] PagedRequest request, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetAllPaymentsQuery(request), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    [HttpGet("payments/{id:guid}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPaymentById(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetPaymentByIdQuery(id), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Records a payment against one invoice (partial payments over time are the installments).</summary>
    [HttpPost("payments")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordPayment([FromBody] RecordPaymentModel model, CancellationToken cancellationToken = default)
    {
        model = model with { CreatedByEmail = GetUserEmailFromClaims(), CreatedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new RecordPaymentCommand(model), cancellationToken);
        return result.IsFailure
            ? ToProblem(result.Error)
            : CreatedAtAction(nameof(GetPaymentById), new { id = result.Value.Id }, result.Value);
    }

    /// <summary>"Pay family balance": one amount split across the family's open invoices, oldest due date first.</summary>
    [HttpPost("payments/family")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(List<PaymentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PayFamilyBalance([FromBody] PayFamilyBalanceModel model, CancellationToken cancellationToken = default)
    {
        model = model with { CreatedByEmail = GetUserEmailFromClaims(), CreatedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new PayFamilyBalanceCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : StatusCode(StatusCodes.Status201Created, result.Value);
    }

    /// <summary>Voids a receipt. Owner only. Reasons: mistake, wrongAmount, refunded, other.</summary>
    [HttpPost("payments/{id:guid}/void")]
    [RequireSuperAdmin]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VoidPayment(Guid id, [FromBody] VoidModel model, CancellationToken cancellationToken = default)
    {
        model = model with { Id = id, VoidedByEmail = GetUserEmailFromClaims(), VoidedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new VoidPaymentCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    // ── Expenses ────────────────────────────────────────────────────────────────────────────────────
    /// <summary>The expenses list. Salaries are left out unless the caller is the owner.</summary>
    [HttpPost("expenses/search")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(PagedResult<ExpenseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchExpenses([FromBody] PagedRequest request, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetAllExpensesQuery(request), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Adds an expense. Salaries are owner only; the Other category needs a note.</summary>
    [HttpPost("expenses")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(ExpenseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateExpense(
        [FromBody] ExpenseModel model,
        [FromServices] Shared.Application.Contracts.IBranchContext branchContext,
        [FromServices] Shared.Application.Contracts.ITenantContext tenantContext,
        CancellationToken cancellationToken = default)
    {
        model = model with { CreatedByEmail = GetUserEmailFromClaims(), CreatedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new CreateExpenseCommand(model, branchContext.BranchId, tenantContext.TenantId), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : StatusCode(StatusCodes.Status201Created, result.Value);
    }

    /// <summary>Voids an expense: the owner any, a manager only the ones they entered. Reasons: mistake, wrongDetails, moneyBack, other.</summary>
    [HttpPost("expenses/{id:guid}/void")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(ExpenseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VoidExpense(Guid id, [FromBody] VoidModel model, CancellationToken cancellationToken = default)
    {
        model = model with { Id = id, VoidedByEmail = GetUserEmailFromClaims(), VoidedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new VoidExpenseCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }
}
