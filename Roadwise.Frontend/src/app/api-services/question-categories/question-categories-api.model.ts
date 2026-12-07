import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Ista ograničenja kao QuestionCategoryEntity.Constraints na backendu. */
export const QUESTION_CATEGORY_CONSTRAINTS = {
  nameMaxLength: 50,
  descriptionMaxLength: 300
} as const;

// === QUERIES (READ) ===

/**
 * Query parameters for GET /QuestionCategories
 * Corresponds to: ListQuestionCategoriesQuery.cs
 */
export class ListQuestionCategoriesRequest extends BasePagedQuery {
  /** dio naziva */
  search?: string | null;
  /** true = samo uključene, false = samo isključene, null = sve */
  isEnabled?: boolean | null;
}

/**
 * Response item for GET /QuestionCategories
 * Corresponds to: ListQuestionCategoriesQueryDto.cs
 */
export interface ListQuestionCategoriesQueryDto {
  id: number;
  name: string;
  description: string | null;
  isEnabled: boolean;
}

export type ListQuestionCategoriesResponse = PageResult<ListQuestionCategoriesQueryDto>;

/**
 * Response for GET /QuestionCategories/{id}
 * Corresponds to: GetQuestionCategoryByIdQueryDto.cs
 */
export interface GetQuestionCategoryByIdQueryDto {
  id: number;
  name: string;
  description: string | null;
  isEnabled: boolean;
}

// === COMMANDS (WRITE) ===

/**
 * Body for POST /QuestionCategories and PUT /QuestionCategories/{id} (Admin)
 * Corresponds to: CreateQuestionCategoryCommand.cs / UpdateQuestionCategoryCommand.cs
 */
export interface SaveQuestionCategoryCommand {
  name: string;
  description: string | null;
  isEnabled: boolean;
}
