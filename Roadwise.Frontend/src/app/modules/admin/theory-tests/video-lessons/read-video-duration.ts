/**
 * Reads the length of a chosen video file in whole seconds, without uploading it.
 * Rejects when the browser cannot play the file or the file does not say how long it is.
 */
export function readVideoDuration(file: File): Promise<number> {
  return new Promise((resolve, reject) => {
    const url = URL.createObjectURL(file);
    const video = document.createElement('video');
    const finish = (done: () => void) => {
      URL.revokeObjectURL(url); // a blob: URL keeps the file in memory until it is revoked
      done();
    };

    video.preload = 'metadata'; // only the header of the file is read, not the whole video
    video.onloadedmetadata = () =>
      finish(() =>
        Number.isFinite(video.duration) && video.duration > 0
          ? resolve(Math.max(1, Math.round(video.duration)))
          : reject(new Error('unknown duration'))
      );
    video.onerror = () => finish(() => reject(new Error('unreadable video')));
    video.src = url;
  });
}
