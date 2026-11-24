using University_Domain.Common;

namespace University_Domain.Entities
{
    public class CourseEnrollment : BaseEntity
    {
        public int CourseId { get; set; }
        public int StudentId { get; set; }
        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

        public Course Course { get; set; } = null!;
        public StudentProfile Student { get; set; } = null!;
    }
}
