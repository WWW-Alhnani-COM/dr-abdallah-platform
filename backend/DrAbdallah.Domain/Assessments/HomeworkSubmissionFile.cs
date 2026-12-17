namespace DrAbdallah.Domain.Assessments;

public sealed class HomeworkSubmissionFile
{
    public Guid Id { get; set; }
    public Guid SubmissionId { get; set; }
    public Guid PrivateFileId { get; set; }
}
