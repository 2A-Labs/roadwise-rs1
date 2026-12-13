import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Same limits as TheoryTestEntity.Constraints on the backend. */
export const THEORY_TEST_CONSTRAINTS = {
  titleMaxLength: 100,
  descriptionMaxLength: 500,
  passPercentageMin: 1,
  passPercentageMax: 100,
  timeLimitMinutesMin: 1,
  timeLimitMinutesMax: 180
} as const;

/** Same numbers as TheoryTestStatus.cs (the backend sends it as a number). */
export enum TheoryTestStatus {
  Draft = 0,
  Published = 1,
  Unpublished = 2
}

// === QUERIES (READ) ===

/**
 * Query parameters for GET /TheoryTests
 * Corresponds to: ListTheoryTestsQuery.cs
 */
export class ListTheoryTestsRequest extends BasePagedQuery {
  /** part of the title */
  search?: string | null;
  /** only tests in this status; a candidate always gets published ones only */
  status?: TheoryTestStatus | null;
}

/**
 * Response item for GET /TheoryTests
 * Corresponds to: ListTheoryTestsQueryDto.cs
 */
export interface ListTheoryTestsQueryDto {
  id: number;
  title: string;
  description: string | null;
  passPercentage: number;
  /** time for one attempt in minutes; null = no time limit */
  timeLimitMinutes: number | null;
  status: TheoryTestStatus;
  publishedAtUtc: string | null;
  createdAtUtc: string;
  /** a test without questions cannot be published */
  questionCount: number;
}

export type ListTheoryTestsResponse = PageResult<ListTheoryTestsQueryDto>;

/**
 * Response for GET /TheoryTests/{id}
 * Corresponds to: GetTheoryTestByIdQueryDto.cs
 */
export interface GetTheoryTestByIdQueryDto {
  id: number;
  title: string;
  description: string | null;
  passPercentage: number;
  timeLimitMinutes: number | null;
  status: TheoryTestStatus;
  publishedAtUtc: string | null;
  createdAtUtc: string;
}

// === COMMANDS (WRITE) ===

/**
 * Body for POST /TheoryTests and PUT /TheoryTests/{id} (Admin)
 * Corresponds to: CreateTheoryTestCommand.cs / UpdateTheoryTestCommand.cs
 */
export interface SaveTheoryTestCommand {
  title: string;
  description: string | null;
  passPercentage: number;
  /** optional, 1–180 minutes; null = no time limit */
  timeLimitMinutes: number | null;
}
