using CampusServices.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using University_Application.Interfaces.Repositories;
using University_Domain.Entities;

namespace University_Infrastructure.Persistence.Repositories
{
    public class CourseRepository : Repository<Course>, ICourseRepository
    {
        public CourseRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<int> GetStudentCountAsync(
            int courseId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Set<CourseEnrollment>()
                .CountAsync(e => e.CourseId == courseId, cancellationToken);
        }

        public async Task<IReadOnlyDictionary<int, int>> GetStudentCountsAsync(
            IEnumerable<int> courseIds,
            CancellationToken cancellationToken = default)
        {
            List<int> ids = courseIds.Distinct().ToList();

            if (ids.Count == 0)
            {
                return new Dictionary<int, int>();
            }

            return await _context.Set<CourseEnrollment>()
                .Where(e => ids.Contains(e.CourseId))
                .GroupBy(e => e.CourseId)
                .Select(g => new { CourseId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(
                    x => x.CourseId,
                    x => x.Count,
                    cancellationToken);
        }

        public async Task<bool> HasAcademicRecordsAsync(
            int courseId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Set<AttendanceSession>()
                       .AnyAsync(s => s.CourseId == courseId, cancellationToken)
                || await _context.Set<Assignment>()
                       .AnyAsync(a => a.CourseId == courseId, cancellationToken)
                || await _context.Set<Quiz>()
                       .AnyAsync(q => q.CourseId == courseId, cancellationToken);
        }
    }
}
