using Dojo.Application.Dtos.Invoices;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;

namespace Dojo.Application.Mappings.Invoices;

public static class InvoiceMappings
{
    public static InvoiceDto ToDto(this Invoice invoice, string currency, DateOnly today)
        => new()
        {
            Id                 = invoice.Id,
            Number             = invoice.Number,
            BranchId           = invoice.BranchId,
            FamilyId           = invoice.FamilyId,
            Currency           = currency,
            BillToFamilyName   = invoice.BillToFamilyName,
            BillToGuardianName = invoice.BillToGuardianName,
            BillToPhone        = invoice.BillToPhone,
            IssueDate          = invoice.IssueDate,
            DueDate            = invoice.DueDate,
            Kind               = invoice.Kind.ToString(),
            Total              = invoice.Total,
            AmountPaid         = invoice.AmountPaid,
            Balance            = invoice.Balance,
            PaymentStatus      = invoice.PaymentStatus.ToString(),
            Status             = invoice.Status.ToString(),
            IsOverdue          = invoice.IsOverdue(today),
            VoidedOn           = invoice.VoidedOn,
            VoidedBy           = invoice.VoidedByName ?? invoice.VoidedByEmail,
            VoidReason         = invoice.VoidReason,
            VoidNote           = invoice.VoidNote,
            LastReceiptNumber  = invoice.LastReceiptNumber,
            Lines = invoice.Lines
                .OrderBy(l => l.SortOrder)
                .Select(l => new InvoiceLineDto
                {
                    Type         = l.Type.ToString(),
                    Description  = l.Description,
                    StudentId    = l.StudentId,
                    EnrollmentId = l.EnrollmentId,
                    Amount       = l.Amount
                }).ToList(),
            Payments = invoice.Payments
                .OrderBy(p => p.PaidOn).ThenBy(p => p.ReceiptNumber)
                .Select(p => p.ToDto(currency, invoice.Number))
                .ToList(),
            Enrollments = invoice.Enrollments
                .OrderBy(e => e.StartDate)
                .Select(e => new InvoiceEnrollmentDto
                {
                    Id          = e.Id,
                    StudentId   = e.StudentId,
                    PlanName    = e.PlanName,
                    StartDate   = e.StartDate,
                    EndDate     = e.EndDate,
                    Kind        = e.Kind.ToString(),
                    Total       = e.Total,
                    IsCancelled = e.IsCancelled
                }).ToList(),
            CreatedOn = invoice.CreatedOn,
            CreatedBy = string.IsNullOrWhiteSpace(invoice.CreatedByName) ? invoice.CreatedByEmail : invoice.CreatedByName
        };

    public static PaymentDto ToDto(this Payment payment, string currency, string? invoiceNumber = null)
        => new()
        {
            Id            = payment.Id,
            ReceiptNumber = payment.ReceiptNumber,
            InvoiceId     = payment.InvoiceId,
            InvoiceNumber = invoiceNumber ?? payment.Invoice?.Number,
            FamilyId      = payment.FamilyId,
            BranchId      = payment.BranchId,
            Currency      = currency,
            Amount        = payment.Amount,
            Method        = payment.Method.ToString(),
            Reference     = payment.Reference,
            Note          = payment.Note,
            PaidOn        = payment.PaidOn,
            ReceivedBy    = string.IsNullOrWhiteSpace(payment.CreatedByName) ? payment.CreatedByEmail : payment.CreatedByName,
            Status        = payment.Status.ToString(),
            VoidedOn      = payment.VoidedOn,
            VoidedBy      = payment.VoidedByName ?? payment.VoidedByEmail,
            VoidReason    = payment.VoidReason,
            VoidNote      = payment.VoidNote,
            CreatedOn     = payment.CreatedOn
        };

    /// <summary>The invoice number for a series: <c>DTA-2026-00042</c>.</summary>
    public static string FormatInvoiceNumber(string series, int year, int seq) => $"{series}-{year}-{seq:00000}";

    /// <summary>The receipt number for a series: <c>R-DTA-2026-00017</c>.</summary>
    public static string FormatReceiptNumber(string series, int year, int seq) => $"R-{series}-{year}-{seq:00000}";
}
