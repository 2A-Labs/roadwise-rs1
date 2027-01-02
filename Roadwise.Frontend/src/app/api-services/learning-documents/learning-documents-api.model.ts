import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Same limits as LearningDocumentEntity.Constraints on the backend. */
export const LEARNING_DOCUMENT_CONSTRAINTS = {
  titleMaxLength: 100,
  descriptionMaxLength: 500,
  fileMaxBytes: 20 * 1024 * 1024
} as const;

/**
 * Query parameters for GET /LearningDocuments
 * Corresponds to: ListLearningDocumentsQuery.cs
 */
export class ListLearningDocumentsRequest extends BasePagedQuery {
  /** part of the title */
  search?: string | null;
  questionCategoryId?: number | null;
}

/**
 * Response item for GET /LearningDocuments
 * Corresponds to: ListLearningDocumentsQueryDto.cs
 */
export interface ListLearningDocumentsQueryDto {
  id: number;
  title: string;
  description: string | null;
  questionCategoryId: number;
  questionCategoryName: string;
  /** relative URL, used with the apiUrl pipe */
  fileUrl: string;
  sizeBytes: number;
  createdAtUtc: string;
}

export type ListLearningDocumentsResponse = PageResult<ListLearningDocumentsQueryDto>;

/**
 * Fields for POST /LearningDocuments (sent as multipart/form-data)
 * Corresponds to: CreateLearningDocumentCommand.cs
 */
export interface CreateLearningDocumentCommand {
  title: string;
  description: string | null;
  questionCategoryId: number;
  file: File;
}
