namespace Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Delete;

/// <summary>Deletes a video lesson and its file (#49). Only the owner (Admin).</summary>
public sealed class DeleteVideoLessonCommand : IRequest<Unit>
{
    public int Id { get; set; }
}
