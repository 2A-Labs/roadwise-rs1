import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Same limits as QuestionCategoryEntity.Constraints on the backend. */
export const QUESTION_CATEGORY_CONSTRAINTS = {
  nameMaxLength: 50,
  descriptionMaxLength: 300,
  pointsMin: 1,
  pointsMax: 5
} as const;

// === QUERIES (READ) ===

/**
 * Query parameters for GET /QuestionCategories
 * Corresponds to: ListQuestionCategoriesQuery.cs
 */
export class ListQuestionCategoriesRequest extends BasePagedQuery {
  /** part of the name */
  search?: string | null;
  /** true = enabled only, false = disabled only, null = all */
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
  /** points every question of this category is worth (1–5) */
  points: number;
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
  /** points every question of this category is worth (1–5) */
  points: number;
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
  /** points every question of this category is worth (1–5) */
  points: number;
  isEnabled: boolean;
}
