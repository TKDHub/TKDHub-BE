namespace Shared.Domain.Enums;

public enum UserRoleEnum : short
{
    SuberAdmin    = 1,
    Admin = 2,
    Coach    = 3,
    Student  = 4,

    /// <summary>Platform operator, above every tenant: sees and manages all tenants. Not assignable by tenant owners.</summary>
    Root     = 5
}
