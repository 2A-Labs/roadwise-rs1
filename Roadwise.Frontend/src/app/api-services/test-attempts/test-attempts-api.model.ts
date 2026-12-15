import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

// === COMMANDS (WRITE) ===

/**
 * Body for POST /TestAttempts
 * Corresponds to: StartTestAttemptCommand.cs
 */
export interface StartTestAttemptCommand {
  theoryTestId: number;
}

/**
 * Body for PUT /TestAttempts/{id}/Questions/{questionId}
 * Corresponds to: SaveAttemptAnswerCommand.cs (the ids come from the route)
 */
export interface SaveAttemptAnswerCommand {
  /** the whole selection for the question; an empty list clears it */
  answerIds: number[];
}

// === QUERIES (READ) ===

/**
 * Query parameters for GET /TestAttempts (test history, #46)
 * Corresponds to: ListMyTestAttemptsQuery.cs
 */
export class ListMyTestAttemptsRequest extends BasePagedQuery {}

/**
 * Response item for GET /TestAttempts
 * Corresponds to: ListMyTestAttemptsQueryDto.cs
 */
export interface ListMyTestAttemptsQueryDto {
  id: number;
  theoryTestId: number;
  theoryTestTitle: string;
  submittedAtUtc: string;
  score: number;
  maxScore: number;
  /** rounded down, the same as on the result page */
  percentage: number;
  passed: boolean;
}

export type ListMyTestAttemptsResponse = PageResult<ListMyTestAttemptsQueryDto>;

/**
 * Response for GET /TestAttempts/{id}
 * Corresponds to: GetTestAttemptByIdQueryDto.cs
 */
export interface GetTestAttemptByIdQueryDto {
  id: number;
  theoryTestTitle: string;
  /** seconds left when the server answered (null = no time limit); the page counts down from it */
  secondsLeft: number | null;
  questions: AttemptQuestionDto[];
}

export interface AttemptQuestionDto {
  id: number;
  text: string;
  /** relative URL, shown with the apiUrl pipe */
  imagePath: string | null;
  /** area of the question (its category) */
  questionCategoryName: string;
  points: number;
  /** already in order */
  answers: AttemptAnswerDto[];
  /** answers the candidate already saved for this question */
  selectedAnswerIds: number[];
}

/**
 * Response for GET /TestAttempts/{id}/Result
 * Corresponds to: GetTestAttemptResultQueryDto.cs
 */
export interface GetTestAttemptResultQueryDto {
  id: number;
  theoryTestId: number;
  theoryTestTitle: string;
  submittedAtUtc: string;
  /** seconds from start to submit */
  timeUsedSeconds: number;
  /** null = no time limit */
  timeLimitMinutes: number | null;
  score: number;
  maxScore: number;
  /** rounded down */
  percentage: number;
  passPercentage: number;
  passed: boolean;
  correctCount: number;
  questionCount: number;
  /** alphabetical */
  categories: CategoryResultDto[];
  /** wrong and unanswered questions, in test order */
  mistakes: MistakeDto[];
}

export interface MistakeDto {
  questionId: number;
  /** position of the question in the test */
  orderNumber: number;
  text: string;
  /** relative URL, shown with the apiUrl pipe */
  imagePath: string | null;
  /** empty if the question was not answered */
  markedAnswers: string[];
  correctAnswers: string[];
}

export interface CategoryResultDto {
  name: string;
  score: number;
  maxScore: number;
  correctCount: number;
  questionCount: number;
}

/** No isCorrect on purpose: the candidate must not see the solution. */
export interface AttemptAnswerDto {
  id: number;
  text: string;
}
