using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class CourseGradeDto
{
    public Guid EnrollmentId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public double? Grade { get; set; }
}

public class CourseGradeUpdateDto
{
    public Guid EnrollmentId { get; set; }

    [Range(0d, 10d, ErrorMessage = "Điểm phải từ 0 đến 10.")]
    public double? Grade { get; set; }
}
