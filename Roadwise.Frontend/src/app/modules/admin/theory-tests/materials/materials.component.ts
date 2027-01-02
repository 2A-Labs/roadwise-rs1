import { Component, HostListener, inject, ViewChild } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { ToasterService } from '../../../../core/services/toaster.service';
import { LearningDocumentsComponent } from '../learning-documents/learning-documents.component';
import { VideoLessonsComponent } from '../video-lessons/video-lessons.component';

type FileKind = 'video' | 'document' | 'other';

/**
 * Materials of the owner (/admin/materials): video lessons (#48) and documents (#50) on one page.
 * A file can be dropped anywhere on the page; its type decides which card gets it.
 */
@Component({
  selector: 'app-materials',
  standalone: false,
  templateUrl: './materials.component.html',
  styleUrls: ['../../../../../styles/portal.scss', '../learning-content/learning-content.component.scss'],
})
export class MaterialsComponent {
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);

  @ViewChild(VideoLessonsComponent) private videos!: VideoLessonsComponent;
  @ViewChild(LearningDocumentsComponent) private documents!: LearningDocumentsComponent;

  /** what is being dragged over the page right now, null = nothing */
  dragged: FileKind | null = null;

  /**
   * preventDefault is needed for every dragged file: without it the browser would leave the page and open the file.
   * The file itself cannot be read before the drop, but its type already can.
   */
  @HostListener('document:dragover', ['$event'])
  onDragOver(event: DragEvent): void {
    if (event.dataTransfer?.types.includes('Files')) {
      event.preventDefault();
      this.dragged = this.kindOf(event.dataTransfer.items[0]?.type ?? '');
    }
  }

  /** dragleave also fires between elements of the page; without relatedTarget the file has left the window. */
  @HostListener('document:dragleave', ['$event'])
  onDragLeave(event: DragEvent): void {
    if (!event.relatedTarget) {
      this.dragged = null;
    }
  }

  @HostListener('document:drop', ['$event'])
  onDrop(event: DragEvent): void {
    const file = event.dataTransfer?.files[0];
    if (!file) {
      return; // e.g. dragged text
    }
    event.preventDefault();
    this.dragged = null;

    switch (this.kindOf(file.type)) {
      case 'video':
        this.videos.dropFile(file);
        break;
      case 'document':
        this.documents.dropFile(file);
        break;
      default:
        this.toaster.error(this.translate.instant('OWNER.LEARNING.DROP_WRONG_TYPE'));
    }
  }

  private kindOf(type: string): FileKind {
    if (type.startsWith('video/')) {
      return 'video';
    }
    return type === 'application/pdf' ? 'document' : 'other';
  }
}
