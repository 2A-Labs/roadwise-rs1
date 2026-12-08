using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Roadwise.Application.Abstractions;
using Roadwise.Application.Common.Exceptions;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.DeleteImage;
using Roadwise.Application.Modules.TheoryTests.Questions.Commands.UploadImage;
using Roadwise.Domain.Entities.TheoryTests;

namespace Roadwise.Tests.TheoryTestTests.UnitTests;

/// <summary>Uploading and removing question images (#36).</summary>
public class QuestionImageUnitTests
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

    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Database.EnsureCreated();
        return context;
    }

    private static async Task<(int TestId, int QuestionId)> SeedAsync(DatabaseContext context, TheoryTestStatus status = TheoryTestStatus.Draft)
    {
        var test = new TheoryTestEntity { Title = "Probni test", PassPercentage = 80, Status = status };
        var category = new QuestionCategoryEntity { Name = "Znakovi", Points = 3, IsEnabled = true };
        var question = new QuestionEntity { TheoryTest = test, QuestionCategory = category, Text = "Šta znači ovaj znak?", Points = 3, OrderNumber = 1 };
        context.Questions.Add(question);
        await context.SaveChangesAsync(CancellationToken.None);
        return (test.Id, question.Id);
    }

    private static UploadQuestionImageCommand Upload(int testId, int id, byte[] bytes) => new()
    {
        TheoryTestId = testId,
        Id = id,
        Content = new MemoryStream(bytes),
        Length = bytes.Length
    };

    [Fact]
    public async Task Upload_SavesFile_AndReplacingDeletesOldFile()
    {
        using var context = GetInMemoryDbContext();
        var (testId, id) = await SeedAsync(context);
        var storage = new FakeFileStorage();
        var handler = new UploadQuestionImageCommandHandler(context, storage);

        var first = await handler.Handle(Upload(testId, id, PngBytes), CancellationToken.None);
        Assert.EndsWith(".png", first);
        Assert.StartsWith("/uploads/questions/", first);

        var second = await handler.Handle(Upload(testId, id, JpegBytes), CancellationToken.None);
        Assert.EndsWith(".jpg", second);

        var question = await context.Questions.SingleAsync(x => x.Id == id);
        Assert.Equal(second, question.ImagePath);
        Assert.Equal(new[] { second }, storage.Files.Keys); // the first file is gone
    }

    [Fact]
    public async Task Upload_NotAnImage_ThrowsValidation_AndSavesNothing()
    {
        using var context = GetInMemoryDbContext();
        var (testId, id) = await SeedAsync(context);
        var storage = new FakeFileStorage();

        // A text file renamed to .png: the first bytes give it away.
        await Assert.ThrowsAsync<ValidationException>(() => new UploadQuestionImageCommandHandler(context, storage)
            .Handle(Upload(testId, id, "not an image"u8.ToArray()), CancellationToken.None));

        Assert.Empty(storage.Files);
        Assert.Null((await context.Questions.SingleAsync(x => x.Id == id)).ImagePath);
    }

    [Fact]
    public async Task Upload_PublishedTest_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (testId, id) = await SeedAsync(context, TheoryTestStatus.Published);
        var storage = new FakeFileStorage();

        await Assert.ThrowsAsync<RoadwiseConflictException>(() => new UploadQuestionImageCommandHandler(context, storage)
            .Handle(Upload(testId, id, PngBytes), CancellationToken.None));
        Assert.Empty(storage.Files);
    }

    [Fact]
    public void Validator_RejectsEmptyAndTooLargeFile()
    {
        var validator = new UploadQuestionImageCommandValidator();

        Assert.False(validator.Validate(new UploadQuestionImageCommand { Length = 0 }).IsValid);
        Assert.False(validator.Validate(new UploadQuestionImageCommand { Length = QuestionEntity.Constraints.ImageMaxBytes + 1 }).IsValid);
        Assert.True(validator.Validate(new UploadQuestionImageCommand { Length = 1000 }).IsValid);
    }

    [Fact]
    public async Task DeleteImage_ClearsPath_AndDeletesFile()
    {
        using var context = GetInMemoryDbContext();
        var (testId, id) = await SeedAsync(context);
        var storage = new FakeFileStorage();
        await new UploadQuestionImageCommandHandler(context, storage).Handle(Upload(testId, id, PngBytes), CancellationToken.None);

        await new DeleteQuestionImageCommandHandler(context, storage)
            .Handle(new DeleteQuestionImageCommand { TheoryTestId = testId, Id = id }, CancellationToken.None);

        Assert.Null((await context.Questions.SingleAsync(x => x.Id == id)).ImagePath);
        Assert.Empty(storage.Files);
    }
}
