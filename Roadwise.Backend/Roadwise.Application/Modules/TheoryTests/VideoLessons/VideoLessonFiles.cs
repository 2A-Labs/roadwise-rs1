using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace Roadwise.Application.Modules.TheoryTests.VideoLessons;

/// <summary>Saving and deleting video files, in one place for create (#48), update and delete (#49).</summary>
public static class VideoLessonFiles
{
    /// <summary>Sub-folder of wwwroot/uploads for video lessons.</summary>
    public const string Folder = "videos";

    /// <summary>Checks that the content really is a video and saves it. Returns its relative URL.</summary>
    public static async Task<string> SaveAsync(IFileStorage fileStorage, Stream content, CancellationToken ct)
    {
        // Only the first bytes are read here to find the real type. A video can have 200 MB,
        // so it is never loaded into memory as a whole: SaveAsync copies the stream to disk in small parts.
        var header = new byte[VideoFileSignature.HeaderLength];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        var extension = VideoFileSignature.DetectExtension(header.AsSpan(0, read));
        if (extension is null)
            throw new ValidationException([new ValidationFailure("file", "Dozvoljeni su samo MP4 i WEBM video fajlovi.")]);

        content.Position = 0; // back to the start, otherwise the saved file would miss its header
        return await fileStorage.SaveAsync(content, Folder, extension, ct);
    }

    /// <summary>
    /// Deletes a file that no lesson uses anymore. Called after the database is saved, so a failure must not
    /// fail the request: Windows does not delete a file somebody is watching right now. The file then stays on disk
    /// and is only logged.
    /// </summary>
    public static async Task DeleteUnusedAsync(IFileStorage fileStorage, string videoPath, ILogger logger)
    {
        try
        {
            await fileStorage.DeleteAsync(videoPath, CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Unused video file {VideoPath} could not be deleted.", videoPath);
        }
    }
}
