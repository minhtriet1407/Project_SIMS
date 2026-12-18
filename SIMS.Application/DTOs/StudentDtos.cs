using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class StudentDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty; // FK to AppUser
    public string StudentId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Address { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
}

public class CreateStudentDto
{
    [Required(ErrorMessage = "Vui lòng nhập mã sinh viên.")]
    [StringLength(64, ErrorMessage = "Mã sinh viên không được vượt quá 64 ký tự.")]
    [RegularExpression(@"[a-zA-Z0-9][a-zA-Z0-9_-]*", ErrorMessage = "Mã sinh viên phải bắt đầu bằng chữ hoặc số và chỉ gồm chữ không dấu, số, dấu gạch ngang hoặc gạch dưới.")]
    public string StudentId { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập tên.")]
    public string FirstName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập họ và tên đệm.")]
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string? Address { get; set; }
    public Guid DepartmentId { get; set; }
    public string UserId { get; set; } = string.Empty; // Will be set by Controller
}

public class UpdateStudentDto
{
    public Guid Id { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập tên.")]
    public string FirstName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập họ và tên đệm.")]
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string? Address { get; set; }
    public Guid DepartmentId { get; set; }
}
