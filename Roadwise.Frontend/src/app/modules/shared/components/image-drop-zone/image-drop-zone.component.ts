import { Component, EventEmitter, Input, OnChanges, OnDestroy, Output, SimpleChanges } from '@angular/core';

/** Image types the backend accepts (it checks the real type from the file's first bytes). */
const ACCEPTED_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

/**
 * Image picker with drag and drop and a preview before upload.
 * It does not upload anything itself: the parent keeps the chosen file and sends it when the form is saved.
 *
 *   <app-image-drop-zone
 *     [imageUrl]="question.imageUrl"          <!-- current saved image (relative URL) or null -->
 *     [file]="imageFile" (fileChange)="imageFile = $event"
 *     [removed]="removeImage" (removedChange)="removeImage = $event"
 *     [maxBytes]="2 * 1024 * 1024" />
 */
@Component({
  selector: 'app-image-drop-zone',
  standalone: false,
  templateUrl: './image-drop-zone.component.html',
  styleUrl: './image-drop-zone.component.scss'
})
export class ImageDropZoneComponent implements OnChanges, OnDestroy {
  /** Image that is already saved on the server (relative URL), or null. */
  @Input() imageUrl: string | null = null;

  /** File chosen but not yet uploaded. */
  @Input() file: File | null = null;
  @Output() fileChange = new EventEmitter<File | null>();

  /** true = the saved image will be removed when the form is saved. */
  @Input() removed = false;
  @Output() removedChange = new EventEmitter<boolean>();

  @Input() maxBytes = 2 * 1024 * 1024;
  @Input() disabled = false;

  readonly accept = ACCEPTED_TYPES.join(',');

  /** Local URL (blob:...) for the preview of the chosen file. */
  previewUrl: string | null = null;
  isDragOver = false;
  /** Translation key of the last error, e.g. a wrong type or a file that is too big. */
  errorKey: string | null = null;

  get maxMegabytes(): number {
    return Math.round(this.maxBytes / (1024 * 1024));
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['file']) {
      this.updatePreview();
    }
  }

  ngOnDestroy(): void {
    this.revokePreview();
  }

  onDragOver(event: DragEvent): void {
    // preventDefault is required, otherwise the browser does not allow a drop here (it would open the file instead).
    event.preventDefault();
    if (!this.disabled) {
      this.isDragOver = true;
    }
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    this.isDragOver = false;
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.isDragOver = false;
    if (this.disabled) {
      return;
    }
    this.pick(event.dataTransfer?.files?.[0] ?? null);
  }

  onFileInput(input: HTMLInputElement): void {
    this.pick(input.files?.[0] ?? null);
    // Clear the input, so choosing the same file again still fires "change".
    input.value = '';
  }

  clearFile(event: Event): void {
    event.stopPropagation();
    this.errorKey = null;
    this.fileChange.emit(null);
  }

  remove(event: Event): void {
    event.stopPropagation();
    this.removedChange.emit(true);
  }

  undoRemove(event: Event): void {
    event.stopPropagation();
    this.removedChange.emit(false);
  }

  /** Same checks as the backend (type and size), so the user sees the error before anything is sent. */
  private pick(file: File | null): void {
    if (!file) {
      return;
    }
    if (!ACCEPTED_TYPES.includes(file.type)) {
      this.errorKey = 'IMAGE_UPLOAD.WRONG_TYPE';
      return;
    }
    if (file.size > this.maxBytes) {
      this.errorKey = 'IMAGE_UPLOAD.TOO_LARGE';
      return;
    }
    this.errorKey = null;
    this.fileChange.emit(file);
  }

  private updatePreview(): void {
    this.revokePreview();
    this.previewUrl = this.file ? URL.createObjectURL(this.file) : null;
  }

  /** A blob: URL keeps the file in memory until it is revoked. */
  private revokePreview(): void {
    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl);
      this.previewUrl = null;
    }
  }
}
