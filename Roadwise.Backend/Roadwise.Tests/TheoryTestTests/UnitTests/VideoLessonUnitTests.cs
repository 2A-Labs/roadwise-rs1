using FluentValidation;
using FluentValidation.TestHelper;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.QuestionCategories.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Create;
using Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Delete;
using Roadwise.Application.Modules.TheoryTests.VideoLessons.Commands.Update;
using Roadwise.Application.Modules.TheoryTests.VideoLessons.Queries.List;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Listing, uploading (#48), editing and deleting (#49) video lessons.</summary>
public class VideoLessonUnitTests
{
    /// <summary>Keeps "files" in memory instead of wwwroot/uploads.</summary>
    private sealed class FakeFileStorage : IFileStorage
    {
        public Dictionary<string, byte[]> Files { get; } = new();

        /// <summary>true = deleting fails, as on Windows when somebody is watching the video.</summary>
        public bool IsLocked { get; set; }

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
            if (IsLocked)
                throw new IOException("The file is being used by another process.");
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

    private static readonly byte[] Mp4Bytes = [0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p', 1, 2, 3];
    private static readonly byte[] WebmBytes = [0x1A, 0x45, 0xDF, 0xA3, 1, 2, 3, 4, 5];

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

    private static CreateVideoLessonCommand Command(int categoryId, byte[] bytes, string title = "Pravo prednosti") => new()
    {
        Title = title,
        QuestionCategoryId = categoryId,
        DurationSeconds = 480,
        Content = new MemoryStream(bytes),
        Length = bytes.Length
    };

    [Theory]
    [InlineData(true, ".mp4")]
    [InlineData(false, ".webm")]
    public async Task Create_SavesWholeFileAndLesson(bool mp4, string extension)
    {
        using var context = GetInMemoryDbContext();
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        var storage = new FakeFileStorage();
        var bytes = mp4 ? Mp4Bytes : WebmBytes;

        var id = await new CreateVideoLessonCommandHandler(context, storage)
            .Handle(Command(categoryId, bytes, "  Pravo prednosti  "), CancellationToken.None);

        var lesson = await context.VideoLessons.SingleAsync(x => x.Id == id);
        Assert.Equal(("Pravo prednosti", 480, categoryId), (lesson.Title, lesson.DurationSeconds, lesson.QuestionCategoryId));
        Assert.StartsWith("/uploads/videos/", lesson.VideoPath);
        Assert.EndsWith(extension, lesson.VideoPath);
        Assert.Equal(bytes, storage.Files[lesson.VideoPath]); // also the first bytes that were read for the type check
    }

    [Fact]
    public async Task Create_NotAVideo_ThrowsValidation_AndSavesNothing()
    {
        using var context = GetInMemoryDbContext();
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        var storage = new FakeFileStorage();

        await Assert.ThrowsAsync<ValidationException>(() => new CreateVideoLessonCommandHandler(context, storage)
            .Handle(Command(categoryId, "MZ fake.mp4"u8.ToArray()), CancellationToken.None));

        Assert.Empty(storage.Files);
        Assert.Empty(await context.VideoLessons.ToListAsync());
    }

    [Fact]
    public async Task Create_MissingOrDisabledCategory_IsRejected()
    {
        using var context = GetInMemoryDbContext();
        var disabledId = await AddCategoryAsync(context, "Onemogućena", isEnabled: false);
        var storage = new FakeFileStorage();
        var handler = new CreateVideoLessonCommandHandler(context, storage);

        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => handler.Handle(Command(9999, Mp4Bytes), CancellationToken.None));
        await Assert.ThrowsAsync<RoadwiseConflictException>(() => handler.Handle(Command(disabledId, Mp4Bytes), CancellationToken.None));
        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task Create_DatabaseFails_UploadedFileIsRemoved()
    {
        using var context = GetInMemoryDbContext();
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        var storage = new FakeFileStorage();
        context.Fail = true;

        await Assert.ThrowsAsync<DbUpdateException>(() => new CreateVideoLessonCommandHandler(context, storage)
            .Handle(Command(categoryId, Mp4Bytes), CancellationToken.None));

        Assert.Empty(storage.Files);
    }

    [Fact]
    public void Validator_ChecksTitleCategoryDurationAndSize()
    {
        var validator = new CreateVideoLessonCommandValidator();

        validator.TestValidate(Command(1, Mp4Bytes)).ShouldNotHaveAnyValidationErrors();

        var bad = validator.TestValidate(new CreateVideoLessonCommand { Title = "  " });
        bad.ShouldHaveValidationErrorFor(x => x.Title);
        bad.ShouldHaveValidationErrorFor(x => x.QuestionCategoryId);
        bad.ShouldHaveValidationErrorFor(x => x.DurationSeconds);
        bad.ShouldHaveValidationErrorFor("file");

        var tooBig = Command(1, Mp4Bytes);
        tooBig.Length = VideoLessonEntity.Constraints.VideoMaxBytes + 1;
        validator.TestValidate(tooBig).ShouldHaveValidationErrorFor("file");
    }

    [Fact]
    public async Task List_NewestFirst_WithSearchCategoryFilterAndPaging()
    {
        using var context = GetInMemoryDbContext();
        var signs = await AddCategoryAsync(context, "Test znakovi");
        var crossings = await AddCategoryAsync(context, "Test raskrsnice");
        var create = new CreateVideoLessonCommandHandler(context, new FakeFileStorage());
        var first = await create.Handle(Command(signs, Mp4Bytes, "Znakovi opasnosti"), CancellationToken.None);
        var second = await create.Handle(Command(crossings, Mp4Bytes, "Kružni tok"), CancellationToken.None);
        var third = await create.Handle(Command(signs, Mp4Bytes, "Znakovi zabrane"), CancellationToken.None);
        var list = new ListVideoLessonsQueryHandler(context);

        var page = await list.Handle(new ListVideoLessonsQuery { Paging = new PageRequest { Page = 1, PageSize = 2 } }, CancellationToken.None);
        Assert.Equal(new[] { third, second }, page.Items.Select(x => x.Id));
        Assert.Equal((3, 2), (page.TotalItems, page.TotalPages));
        Assert.Equal("Test znakovi", page.Items[0].QuestionCategoryName);

        var search = await list.Handle(new ListVideoLessonsQuery { Search = " znakovi " }, CancellationToken.None);
        Assert.Equal(new[] { third, first }, search.Items.Select(x => x.Id));

        var filtered = await list.Handle(new ListVideoLessonsQuery { QuestionCategoryId = crossings }, CancellationToken.None);
        Assert.Equal(second, Assert.Single(filtered.Items).Id);
    }

    [Fact]
    public async Task DeleteCategory_UsedByLesson_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        await new CreateVideoLessonCommandHandler(context, new FakeFileStorage())
            .Handle(Command(categoryId, Mp4Bytes), CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => new DeleteQuestionCategoryCommandHandler(context)
            .Handle(new DeleteQuestionCategoryCommand { Id = categoryId }, CancellationToken.None));
    }

    // === EDIT AND DELETE (#49) ===

    private static UpdateVideoLessonCommand Edit(int id, int categoryId, byte[]? newVideo = null) => new()
    {
        Id = id,
        Title = " Novi naziv ",
        Description = " Novi opis ",
        QuestionCategoryId = categoryId,
        DurationSeconds = newVideo is null ? 0 : 90,
        Content = newVideo is null ? Stream.Null : new MemoryStream(newVideo),
        Length = newVideo?.Length ?? 0
    };

    private static Task UpdateAsync(DatabaseContext context, IFileStorage storage, UpdateVideoLessonCommand command) =>
        new UpdateVideoLessonCommandHandler(context, storage, NullLogger<UpdateVideoLessonCommandHandler>.Instance)
            .Handle(command, CancellationToken.None);

    private static Task DeleteAsync(DatabaseContext context, IFileStorage storage, int id) =>
        new DeleteVideoLessonCommandHandler(context, storage, NullLogger<DeleteVideoLessonCommandHandler>.Instance)
            .Handle(new DeleteVideoLessonCommand { Id = id }, CancellationToken.None);

    private static async Task<(int CategoryId, VideoLessonEntity Lesson)> AddLessonAsync(DatabaseContext context, IFileStorage storage)
    {
        var categoryId = await AddCategoryAsync(context, "Test oblast");
        var id = await new CreateVideoLessonCommandHandler(context, storage).Handle(Command(categoryId, Mp4Bytes), CancellationToken.None);
        return (categoryId, await context.VideoLessons.SingleAsync(x => x.Id == id));
    }

    [Fact]
    public async Task Update_WithoutFile_ChangesTexts_AndKeepsVideo()
    {
        using var context = GetInMemoryDbContext();
        var storage = new FakeFileStorage();
        var (_, lesson) = await AddLessonAsync(context, storage);
        var otherCategory = await AddCategoryAsync(context, "Druga oblast");
        var path = lesson.VideoPath;

        await UpdateAsync(context, storage, Edit(lesson.Id, otherCategory));

        Assert.Equal(("Novi naziv", "Novi opis", otherCategory), (lesson.Title, lesson.Description, lesson.QuestionCategoryId));
        Assert.Equal((path, 480), (lesson.VideoPath, lesson.DurationSeconds)); // video and its duration are the same
        Assert.Equal(new[] { path }, storage.Files.Keys);
    }

    [Fact]
    public async Task Update_WithFile_ReplacesVideo_AndDeletesOldFile()
    {
        using var context = GetInMemoryDbContext();
        var storage = new FakeFileStorage();
        var (categoryId, lesson) = await AddLessonAsync(context, storage);

        await UpdateAsync(context, storage, Edit(lesson.Id, categoryId, WebmBytes));

        Assert.EndsWith(".webm", lesson.VideoPath);
        Assert.Equal(90, lesson.DurationSeconds);
        Assert.Equal(WebmBytes, Assert.Single(storage.Files).Value);
        Assert.True(storage.Files.ContainsKey(lesson.VideoPath));
    }

    [Fact]
    public async Task Update_NotAVideoOrDatabaseFails_KeepsOldVideo()
    {
        using var context = GetInMemoryDbContext();
        var storage = new FakeFileStorage();
        var (categoryId, lesson) = await AddLessonAsync(context, storage);
        var path = lesson.VideoPath;

        await Assert.ThrowsAsync<ValidationException>(() =>
            UpdateAsync(context, storage, Edit(lesson.Id, categoryId, "MZ fake.mp4"u8.ToArray())));
        Assert.Equal(new[] { path }, storage.Files.Keys);

        context.Fail = true;
        await Assert.ThrowsAsync<DbUpdateException>(() => UpdateAsync(context, storage, Edit(lesson.Id, categoryId, WebmBytes)));
        Assert.Equal(new[] { path }, storage.Files.Keys); // the new file was removed, the old one is still there
    }

    [Fact]
    public async Task Update_DisabledCategory_OnlyTheCurrentOneIsAllowed()
    {
        using var context = GetInMemoryDbContext();
        var storage = new FakeFileStorage();
        var (categoryId, lesson) = await AddLessonAsync(context, storage);
        var otherDisabled = await AddCategoryAsync(context, "Onemogućena", isEnabled: false);
        (await context.QuestionCategories.SingleAsync(x => x.Id == categoryId)).IsEnabled = false;
        await context.SaveChangesAsync(CancellationToken.None);

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => UpdateAsync(context, storage, Edit(lesson.Id, otherDisabled)));
        await UpdateAsync(context, storage, Edit(lesson.Id, categoryId)); // keeping its own category is fine

        Assert.Equal("Novi naziv", lesson.Title);
    }

    [Fact]
    public void UpdateValidator_VideoIsOptional_ButCheckedWhenSent()
    {
        var validator = new UpdateVideoLessonCommandValidator();
        validator.TestValidate(Edit(1, 1)).ShouldNotHaveAnyValidationErrors();

        var bad = Edit(1, 0, Mp4Bytes);
        bad.Title = " ";
        bad.DurationSeconds = 0;
        bad.Length = VideoLessonEntity.Constraints.VideoMaxBytes + 1;
        var result = validator.TestValidate(bad);
        result.ShouldHaveValidationErrorFor(x => x.Title);
        result.ShouldHaveValidationErrorFor(x => x.QuestionCategoryId);
        result.ShouldHaveValidationErrorFor(x => x.DurationSeconds);
        result.ShouldHaveValidationErrorFor("file");
    }

    [Fact]
    public async Task Delete_HidesLesson_AndDeletesFile()
    {
        using var context = GetInMemoryDbContext();
        var storage = new FakeFileStorage();
        var (categoryId, lesson) = await AddLessonAsync(context, storage);

        await DeleteAsync(context, storage, lesson.Id);

        Assert.Empty(await context.VideoLessons.ToListAsync());
        Assert.True((await context.VideoLessons.IgnoreQueryFilters().SingleAsync()).IsDeleted); // soft delete
        Assert.Empty(storage.Files);
        // the lesson is gone for everyone, so it cannot be edited or deleted again
        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => DeleteAsync(context, storage, lesson.Id));
        await Assert.ThrowsAsync<RoadwiseNotFoundException>(() => UpdateAsync(context, storage, Edit(lesson.Id, categoryId)));
    }

    [Fact]
    public async Task Delete_FileIsBeingWatched_LessonIsStillDeleted()
    {
        using var context = GetInMemoryDbContext();
        var storage = new FakeFileStorage();
        var (_, lesson) = await AddLessonAsync(context, storage);
        storage.IsLocked = true;

        await DeleteAsync(context, storage, lesson.Id);

        Assert.Empty(await context.VideoLessons.ToListAsync());
    }
}
