using APBD_9.Data;
using APBD_9.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APBD_9.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;

    public StudentsController(UniversityTasksDbContext context)
    {
        _context = context;
    }

    [HttpGet("{studentId:int}/dashboard")]
    public async Task<IActionResult> GetStudentDashboard(int studentId)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Where(s => s.StudentId == studentId)
            .Select(s => new StudentDashboardDto
            {
                StudentId = s.StudentId,
                IndexNumber = s.IndexNumber,
                FullName = s.FirstName + " " + s.LastName,
                IsActive = s.IsActive,

                Enrollments = s.Enrollments
                    .Select(e => new StudentEnrollmentDto
                    {
                        EnrollmentId = e.EnrollmentId,
                        CourseId = e.CourseId,
                        CourseCode = e.Course.Code,
                        CourseName = e.Course.Name,
                        EnrolledAt = e.EnrolledAt,
                        Status = e.Status
                    })
                    .ToList(),

                Submissions = s.Submissions
                    .Select(sub => new StudentSubmissionDto
                    {
                        SubmissionId = sub.SubmissionId,
                        AssignmentId = sub.AssignmentId,
                        AssignmentTitle = sub.Assignment.Title,
                        CourseCode = sub.Assignment.Course.Code,
                        RepositoryUrl = sub.RepositoryUrl,
                        SubmittedAt = sub.SubmittedAt,
                        Status = sub.Status,
                        Score = sub.Score,
                        Feedback = sub.Feedback
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (student == null)
        {
            return NotFound($"Student with id {studentId} was not found.");
        }

        return Ok(student);
    }
}