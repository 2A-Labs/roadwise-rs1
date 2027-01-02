using FluentValidation;
using FluentValidation.TestHelper;
using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.LearningDocuments.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.LearningDocuments.Queries.List;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Delete;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Listing and uploading PDF documents (#50).</summary>
public class LearningDocumentUnitTests
{
    /// <summary>Keeps "files" in memory instead of wwwroot/uploads.</summary>
    private sealed class FakeFileStorage : IFileStorage
    {
        public Dictionary<string, byte[]> Files { get; } = new();

        public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct = default)
        {
            using var ms = new MemoryStream();
            await content.CopyToAsync(ms, ct);
            var url = $"/uploads/{folder}/{Guid.NewGuid():N}{extension}";
            Files[url] = ms.ToArray();
            return url;
        }

        public Task DeleteAsync(string relativeUrl, CancellationToken ct = default)
        {
            Files.Remove(relativeUrl);
            return Task.CompletedTask;
        }
    }

    /// <summary>A database that fails when saving, to check what happens with the uploaded file.</summary>
    private sealed class FailingDbContext(DbContextOptions<DatabaseContext> options) : DatabaseContext(options, new FakeTimeProvider())
    {
        public bool Fail { get; set; }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Fail ? throw new DbUpdateException("save failed") : base.SaveChangesAsync(cancellationToken);
    }

    private static readonly byte[] PdfBytes = "%PDF-1.7 content"u8.ToArray();

    private static FailingDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new FailingDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private static async Task<int> AddCategoryAsync(DatabaseContext context, string name, bool isEnabled = true)
    {
        var category = new QuestionCategoryEntity { Name = name, Points = 3, IsEnabled = isEnabled };
        context.QuestionCategories.Add(category);
        await context.SaveChangesAsync(CancellationToken.None);
        return category.Id;
    }

    private static CreateLearningDocumentCommand Command(int categoryId, byte[] bytes, string title = "Pravo prednosti") => new()
    {
        Title = title,
        QuestionCategoryId = categoryId,
        Content = new MemoryStream(bytes),
        Length = bytes.Length
    };

    [Fact]
    public async Task Create_SavesWholeFileAndDocument()
    {
        using var context = GetInMemoryDbContext();
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        var storage = new FakeFileStorage();

        var id = await new CreateLearningDocumentCommandHandler(context, storage)
            .Handle(Command(categoryId, PdfBytes, "  Sažetak  "), CancellationToken.None);

        var document = await context.LearningDocuments.SingleAsync(x => x.Id == id);
        Assert.Equal(("Sažetak", (long)PdfBytes.Length, categoryId), (document.Title, document.SizeBytes, document.QuestionCategoryId));
        Assert.StartsWith("/uploads/documents/", document.FilePath);
        Assert.EndsWith(".pdf", document.FilePath);
        Assert.Equal(PdfBytes, storage.Files[document.FilePath]); // also the first bytes that were read for the type check
    }

    [Theory]
    [InlineData("PK word.docx")]  // another file type
    [InlineData("%PD")]           // shorter than the signature
    public async Task Create_NotAPdf_ThrowsValidation_AndSavesNothing(string content)
    {
        using var context = GetInMemoryDbContext();
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        var storage = new FakeFileStorage();

        await Assert.ThrowsAsync<ValidationException>(() => new CreateLearningDocumentCommandHandler(context, storage)
            .Handle(Command(categoryId, System.Text.Encoding.ASCII.GetBytes(content)), CancellationToken.None));

        Assert.Empty(storage.Files);
        Assert.Empty(await context.LearningDocuments.ToListAsync());
    }

    [Fact]
    public async Task Create_MissingOrDisabledCategory_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        var disabledId = await AddCategoryAsync(context, "Onemogućena", isEnabled: false);
        var storage = new FakeFileStorage();
        var handler = new CreateLearningDocumentCommandHandler(context, storage);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => handler.Handle(Command(9999, PdfBytes), CancellationToken.None));
        await Assert.ThrowsAsync<RoadwiseConflictException>(() => handler.Handle(Command(disabledId, PdfBytes), CancellationToken.None));
        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task Create_DatabaseFails_UploadedFileIsRemoved()
    {
        using var context = GetInMemoryDbContext();
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        var storage = new FakeFileStorage();
        context.Fail = true;

        await Assert.ThrowsAsync<DbUpdateException>(() => new CreateLearningDocumentCommandHandler(context, storage)
            .Handle(Command(categoryId, PdfBytes), CancellationToken.None));

        Assert.Empty(storage.Files);
    }

    [Fact]
    public void Validator_ChecksTitleCategoryAndSize()
    {
        var validator = new CreateLearningDocumentCommandValidator();

        validator.TestValidate(Command(1, PdfBytes)).ShouldNotHaveAnyValidationErrors();

        var bad = validator.TestValidate(new CreateLearningDocumentCommand { Title = "  " });
        bad.ShouldHaveValidationErrorFor(x => x.Title);
        bad.ShouldHaveValidationErrorFor(x => x.QuestionCategoryId);
        bad.ShouldHaveValidationErrorFor("file");

        var tooBig = Command(1, PdfBytes);
        tooBig.Length = LearningDocumentEntity.Constraints.FileMaxBytes + 1;
        validator.TestValidate(tooBig).ShouldHaveValidationErrorFor("file");
    }

    [Fact]
    public async Task List_NewestFirst_WithSearchCategoryFilterAndPaging()
    {
        using var context = GetInMemoryDbContext();
        var signs = await AddCategoryAsync(context, "Test znakovi");
        var crossings = await AddCategoryAsync(context, "Test raskrsnice");
        var create = new CreateLearningDocumentCommandHandler(context, new FakeFileStorage());
        var first = await create.Handle(Command(signs, PdfBytes, "Znakovi opasnosti"), CancellationToken.None);
        var second = await create.Handle(Command(crossings, PdfBytes, "Kružni tok"), CancellationToken.None);
        var third = await create.Handle(Command(signs, PdfBytes, "Znakovi zabrane"), CancellationToken.None);
        var list = new ListLearningDocumentsQueryHandler(context);

        var page = await list.Handle(new ListLearningDocumentsQuery { Paging = new PageRequest { Page = 1, PageSize = 2 } }, CancellationToken.None);
        Assert.Equal(new[] { third, second }, page.Items.Select(x => x.Id));
        Assert.Equal((3, 2), (page.TotalItems, page.TotalPages));
        Assert.Equal("Test znakovi", page.Items[0].QuestionCategoryName);

        var search = await list.Handle(new ListLearningDocumentsQuery { Search = " znakovi " }, CancellationToken.None);
        Assert.Equal(new[] { third, first }, search.Items.Select(x => x.Id));

        var filtered = await list.Handle(new ListLearningDocumentsQuery { QuestionCategoryId = crossings }, CancellationToken.None);
        Assert.Equal(second, Assert.Single(filtered.Items).Id);
    }

    [Fact]
    public async Task DeleteCategory_UsedByDocument_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        await new CreateLearningDocumentCommandHandler(context, new FakeFileStorage())
            .Handle(Command(categoryId, PdfBytes), CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => new DeleteQuestionCategoryCommandHandler(context)
            .Handle(new DeleteQuestionCategoryCommand { Id = categoryId }, CancellationToken.None));
    }
}
