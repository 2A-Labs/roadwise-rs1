import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Same limits as QuestionEntity.Constraints and AnswerEntity.Constraints on the backend. */
export const QUESTION_CONSTRAINTS = {
  textMaxLength: 1000,
  answersMin: 2,
  answersMax: 4,
  answerTextMaxLength: 500,
  /** QuestionEntity.Constraints.ImageMaxBytes */
  imageMaxBytes: 2 * 1024 * 1024
} as const;

// === QUERIES (READ) ===

/**
 * Query parameters for GET /TheoryTests/{testId}/Questions (Admin)
 * Corresponds to: ListQuestionsQuery.cs (the test id goes in the URL)
 */
export class ListQuestionsRequest extends BasePagedQuery {
  /** part of the question text */
  search?: string | null;
  /** only questions of this category */
  questionCategoryId?: number | null;
}

/** Corresponds to: ListQuestionsAnswerDto (ListQuestionsQueryDto.cs) */
export interface ListQuestionsAnswerDto {
  id: number;
  text: string;
  isCorrect: boolean;
}

/** Corresponds to: ListQuestionsQueryDto.cs */
export interface ListQuestionsQueryDto {
  id: number;
  orderNumber: number;
  text: string;
  points: number;
  questionCategoryId: number;
  questionCategoryName: string;
  /** relative URL, e.g. /uploads/questions/x.jpg (use the apiUrl pipe), or null */
  imageUrl: string | null;
  answers: ListQuestionsAnswerDto[];
}

export type ListQuestionsResponse = PageResult<ListQuestionsQueryDto>;

// === COMMANDS (WRITE) ===

/** Corresponds to: CreateQuestionAnswerItem / UpdateQuestionAnswerItem */
export interface SaveQuestionAnswerItem {
  text: string;
  isCorrect: boolean;
}

/**
 * Body for POST /TheoryTests/{testId}/Questions and PUT /TheoryTests/{testId}/Questions/{id} (Admin)
 * Corresponds to: CreateQuestionCommand.cs / UpdateQuestionCommand.cs
 */
export interface SaveQuestionCommand {
  questionCategoryId: number;
  text: string;
  answers: SaveQuestionAnswerItem[];
}

/** Response of PUT /TheoryTests/{testId}/Questions/{id}/Image */
export interface UploadQuestionImageResponse {
  imageUrl: string;
}
