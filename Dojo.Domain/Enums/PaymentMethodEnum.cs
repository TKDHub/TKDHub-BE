namespace Dojo.Domain.Enums;

public enum PaymentMethodEnum : short
{
    Cash         = 1,
    /// <summary>Shown as "Visa / card".</summary>
    Visa         = 2,
    Cliq         = 3,
    BankTransfer = 4,
    Other        = 5
}
