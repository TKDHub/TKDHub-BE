using Shared.Domain.Enums;

namespace Identity.Application.Models.User
{
    public sealed record UpdateAccountModel
    {
        public Guid UserId { get; set; }
        public string? Email { get; init; }
        public bool? Active { get; init; }
        public List<UserRoleEnum> Roles { get; init; } = new();
        public string? PhoneNumber { get; init; }

        /// <summary>The branches the user belongs to. <c>null</c> leaves them as they are; a list replaces them (an empty list removes all).</summary>
        public List<Guid>? BranchIds { get; init; }

        // Set by controller from JWT claims
        public string ModifiedByEmail { get; set; } = string.Empty;
        public string ModifiedByName { get; set; } = string.Empty;
    }
}
