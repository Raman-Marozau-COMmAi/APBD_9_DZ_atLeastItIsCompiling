using APBD_9.Data;
using APBD_9.DTOs;
using APBD_9.Models;
using Microsoft.EntityFrameworkCore;

namespace APBD_9.Services;

public class SubmissionService
{
    private readonly UniversityTasksDbContext _context;

    public SubmissionService(UniversityTasksDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<SubmissionDto>> CreateSubmissionAsync(CreateSubmissionDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl))
        {
            return ServiceResult<SubmissionDto>.Failure(400, "RepositoryUrl cannot be blank.");
        }

        if (!dto.RepositoryUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<SubmissionDto>.Failure(400, "RepositoryUrl must start with https://.");
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == dto.StudentId);

        if (student == null)
        {
            return ServiceResult<SubmissionDto>.Failure(404, $"Student with id {dto.StudentId} was not found.");
        }

        if (!student.IsActive)
        {
            return ServiceResult<SubmissionDto>.Failure(400, "Student is not active.");
        }

        var assignment = await _context.Assignments
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);

        if (assignment == null)
        {
            return ServiceResult<SubmissionDto>.Failure(404, $"Assignment with id {dto.AssignmentId} was not found.");
        }

        if (!assignment.IsPublished)
        {
            return ServiceResult<SubmissionDto>.Failure(400, "Assignment is not published.");
        }

        var isEnrolled = await _context.Enrollments
            .AnyAsync(e =>
                e.StudentId == dto.StudentId &&
                e.CourseId == assignment.CourseId &&
                (e.Status == "Active" || e.Status == "Completed"));

        if (!isEnrolled)
        {
            return ServiceResult<SubmissionDto>.Failure(
                400,
                "Student is not actively or completedly enrolled in the course that owns this assignment."
            );
        }

        var alreadySubmitted = await _context.Submissions
            .AnyAsync(s =>
                s.StudentId == dto.StudentId &&
                s.AssignmentId == dto.AssignmentId);

        if (alreadySubmitted)
        {
            return ServiceResult<SubmissionDto>.Failure(
                409,
                "The same student cannot submit the same assignment twice."
            );
        }

        var now = DateTime.Now;

        var submission = new Submission
        {
            AssignmentId = dto.AssignmentId,
            StudentId = dto.StudentId,
            RepositoryUrl = dto.RepositoryUrl.Trim(),
            SubmittedAt = now,
            Status = assignment.IsOverdue(now) ? "Late" : "Submitted"
        };

        _context.Submissions.Add(submission);
        await _context.SaveChangesAsync();

        var result = new SubmissionDto
        {
            SubmissionId = submission.SubmissionId,
            StudentId = student.StudentId,
            StudentFullName = student.FullName,
            AssignmentId = assignment.AssignmentId,
            AssignmentTitle = assignment.Title,
            RepositoryUrl = submission.RepositoryUrl,
            SubmittedAt = submission.SubmittedAt,
            Status = submission.Status,
            Score = submission.Score,
            Feedback = submission.Feedback
        };

        return ServiceResult<SubmissionDto>.Success(201, result);
    }

    public async Task<ServiceResult<SubmissionDto>> GradeSubmissionAsync(
        int submissionId,
        GradeSubmissionDto dto)
    {
        if (dto.Score < 0)
        {
            return ServiceResult<SubmissionDto>.Failure(400, "Score cannot be lower than 0.");
        }

        var submission = await _context.Submissions
            .Include(s => s.Assignment)
            .Include(s => s.Student)
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId);

        if (submission == null)
        {
            return ServiceResult<SubmissionDto>.Failure(404, $"Submission with id {submissionId} was not found.");
        }

        if (dto.Score > submission.Assignment.MaxPoints)
        {
            return ServiceResult<SubmissionDto>.Failure(
                400,
                $"Score cannot be higher than assignment max points: {submission.Assignment.MaxPoints}."
            );
        }

        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await _context.SaveChangesAsync();

        var result = new SubmissionDto
        {
            SubmissionId = submission.SubmissionId,
            StudentId = submission.StudentId,
            StudentFullName = submission.Student.FullName,
            AssignmentId = submission.AssignmentId,
            AssignmentTitle = submission.Assignment.Title,
            RepositoryUrl = submission.RepositoryUrl,
            SubmittedAt = submission.SubmittedAt,
            Status = submission.Status,
            Score = submission.Score,
            Feedback = submission.Feedback
        };

        return ServiceResult<SubmissionDto>.Success(200, result);
    }

    public async Task<ServiceResult<object>> DeleteSubmissionAsync(int submissionId)
    {
        var submission = await _context.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId);

        if (submission == null)
        {
            return ServiceResult<object>.Failure(404, $"Submission with id {submissionId} was not found.");
        }

        if (submission.Status.Equals("Graded", StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<object>.Failure(400, "A graded submission cannot be deleted.");
        }

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();

        return ServiceResult<object>.Success(204, new object());
    }
}