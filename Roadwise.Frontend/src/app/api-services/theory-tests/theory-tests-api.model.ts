import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Ista ograničenja kao TheoryTestEntity.Constraints na backendu. */
export const THEORY_TEST_CONSTRAINTS = {
  titleMaxLength: 100,
  descriptionMaxLength: 500,
  passPercentageMin: 1,
  passPercentageMax: 100
} as const;

/** Isti brojevi kao TheoryTestStatus.cs (backend ga šalje kao broj). */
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
  /** dio naziva */
  search?: string | null;
  /** samo testovi u ovom statusu; kandidat uvijek dobija samo objavljene */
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
  status: TheoryTestStatus;
  publishedAtUtc: string | null;
  createdAtUtc: string;
}

export type ListTheoryTestsResponse = PageResult<ListTheoryTestsQueryDto>;

// === COMMANDS (WRITE) ===

/**
 * Body for POST /TheoryTests (Admin)
 * Corresponds to: CreateTheoryTestCommand.cs
 */
export interface CreateTheoryTestCommand {
  title: string;
  description: string | null;
  passPercentage: number;
}
