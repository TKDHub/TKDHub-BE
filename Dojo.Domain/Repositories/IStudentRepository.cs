using Dojo.Domain.Entities;
using Shared.Domain.Pagination;

namespace Dojo.Domain.Repositories;

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>Active, frozen and expired students; a deleted one is not returned.</summary>
    Task<Student?> GetByIdNotDeletedAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Student?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Student?> GetByIdIgnoringFiltersAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Student>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<List<Student>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<PagedResult<Student>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<PagedResult<Student>> GetPagedWithClassAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default);

    /// <summary>Active students whose EndDate has passed, across ALL tenants/branches — for the daily expiry sweep.</summary>
    Task<List<Student>> GetExpiredActiveStudentsAsync(DateOnly asOf, CancellationToken cancellationToken = default);

    /// <summary>Students by id, whatever their status (an expired student the daily sweep marked Inactive can still be renewed).</summary>
    Task<List<Student>> GetByIdsAnyStatusAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Every student of a family, whatever their status (the family discount and the family screen need them all).</summary>
    Task<List<Student>> GetByFamilyAsync(Guid familyId, CancellationToken cancellationToken = default);

    /// <summary>Like <see cref="GetPagedAsync"/> but whatever the status: the app calculates the status badge itself.</summary>
    Task<PagedResult<Student>> GetPagedAllAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default);

    /// <summary>The duplicate check: same name and date of birth at the branch (on edit, excluding the student being edited).</summary>
    Task<bool> ExistsByNameAndBirthAsync(string firstName, string lastName, DateOnly dateOfBirth, Guid branchId, Guid? excludeId, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(string email, Guid? excludeId, CancellationToken cancellationToken = default);
    void Add(Student student);
    void Update(Student student);
    void Remove(Student student);
}
