namespace Shared.Application.Contracts;

public interface IUserContext
{
    /// <summary>Tenant owner — or Root, which includes every owner power.</summary>
    bool IsSuperAdmin { get; }

    /// <summary>Platform operator above every tenant.</summary>
    bool IsRoot { get; }

    /// <summary>The tenant in the signed-in user's token; null when the caller is not signed in.</summary>
    Guid? CallerTenantId { get; }
}
