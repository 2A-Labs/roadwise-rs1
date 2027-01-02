namespace Roadwise.Application.Modules.TheoryTests.LearningDocuments.Queries.List;

/// <summary>Documents for the owner (#50), newest first, paged.</summary>
public sealed class ListLearningDocumentsQuery : BasePagedQuery<ListLearningDocumentsQueryDto>
{
    /// <summary>Part of the title (optional).</summary>
    public string? Search { get; init; }

    /// <summary>Only documents of this category (optional).</summary>
    public int? QuestionCategoryId { get; init; }
}
