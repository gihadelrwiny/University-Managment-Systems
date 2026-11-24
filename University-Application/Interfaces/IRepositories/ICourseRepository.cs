using University_Domain.Entities;

namespace University_Application.Interfaces.Repositories
{
    public interface ICourseRepository : IRepository<Course>
    {
        Task<int> GetStudentCountAsync(
            int courseId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyDictionary<int, int>> GetStudentCountsAsync(
            IEnumerable<int> courseIds,
            CancellationToken cancellationToken = default);

        Task<bool> HasAcademicRecordsAsync(
            int courseId,
            CancellationToken cancellationToken = default);
    }
}
