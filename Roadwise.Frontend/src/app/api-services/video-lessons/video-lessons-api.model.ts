import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Same limits as VideoLessonEntity.Constraints on the backend. */
export const VIDEO_LESSON_CONSTRAINTS = {
  titleMaxLength: 100,
  descriptionMaxLength: 500,
  videoMaxBytes: 200 * 1024 * 1024,
  durationSecondsMax: 4 * 60 * 60
} as const;

/**
 * Query parameters for GET /VideoLessons
 * Corresponds to: ListVideoLessonsQuery.cs
 */
export class ListVideoLessonsRequest extends BasePagedQuery {
  /** part of the title */
  search?: string | null;
  questionCategoryId?: number | null;
}

/**
 * Response item for GET /VideoLessons
 * Corresponds to: ListVideoLessonsQueryDto.cs
 */
export interface ListVideoLessonsQueryDto {
  id: number;
  title: string;
  description: string | null;
  questionCategoryId: number;
  questionCategoryName: string;
  /** relative URL, shown with the apiUrl pipe */
  videoUrl: string;
  durationSeconds: number;
  createdAtUtc: string;
}

export type ListVideoLessonsResponse = PageResult<ListVideoLessonsQueryDto>;

/**
 * Fields for POST /VideoLessons and PUT /VideoLessons/{id} (sent as multipart/form-data)
 * Corresponds to: CreateVideoLessonCommand.cs / UpdateVideoLessonCommand.cs
 */
export interface SaveVideoLessonCommand {
  title: string;
  description: string | null;
  questionCategoryId: number;
  /** read from the file in the browser */
  durationSeconds: number;
  /** required for a new lesson; null when editing = the video stays the same */
  file: File | null;
}
