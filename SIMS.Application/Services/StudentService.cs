using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class StudentService : IStudentService
{
    private readonly IUnitOfWork _unitOfWork;

    public StudentService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<StudentDto>> GetAllStudentsAsync()
    {
        var students = await _unitOfWork.Repository<Student>().GetAllAsync();
        var depts = await _unitOfWork.Repository<Department>().GetAllAsync();

        return students.Where(s => !s.IsDeleted).Select(s => new StudentDto
        {
            Id = s.Id,
            UserId = s.UserId,
            StudentId = s.StudentId,
            DateOfBirth = s.DateOfBirth,
            Address = s.Address,
            DepartmentId = s.DepartmentId,
            DepartmentName = depts.FirstOrDefault(d => d.Id == s.DepartmentId)?.Name ?? "N/A"
        });
    }

    public async Task<StudentDto?> GetStudentByIdAsync(Guid id)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(id);
        if (student == null || student.IsDeleted) return null;

        return new StudentDto
        {
            Id = student.Id,
            UserId = student.UserId,
            StudentId = student.StudentId,
            DateOfBirth = student.DateOfBirth,
            Address = student.Address,
            DepartmentId = student.DepartmentId
        };
    }

    public async Task<bool> CreateStudentAsync(CreateStudentDto dto)
    {
        var student = new Student
        {
            UserId = dto.UserId,
            StudentId = dto.StudentId,
            DateOfBirth = dto.DateOfBirth,
            Address = dto.Address?.Trim() ?? string.Empty,
            DepartmentId = dto.DepartmentId,
            EnrollmentDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Student>().AddAsync(student);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> UpdateStudentAsync(UpdateStudentDto dto)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(dto.Id);
        if (student == null || student.IsDeleted) return false;

        student.DateOfBirth = dto.DateOfBirth;
        student.Address = dto.Address?.Trim() ?? string.Empty;
        student.DepartmentId = dto.DepartmentId;
        student.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<Student>().Update(student);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> DeleteStudentAsync(Guid id)
    {
        var student = await _unitOfWork.Repository<Student>().GetByIdAsync(id);
        if (student == null || student.IsDeleted) return false;

        // Preserve all history, including archived enrollments and records that would cascade on delete.
        if (await _unitOfWork.Repository<Enrollment>().AnyIncludingDeletedAsync(e => e.StudentId == id) ||
            await _unitOfWork.Repository<AcademicRecord>().AnyIncludingDeletedAsync(r => r.StudentId == id))
        {
            return false;
        }

        _unitOfWork.Repository<Student>().Remove(student);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        return (await _unitOfWork.Repository<Department>().GetAllAsync()).Where(d => !d.IsDeleted);
    }
}
