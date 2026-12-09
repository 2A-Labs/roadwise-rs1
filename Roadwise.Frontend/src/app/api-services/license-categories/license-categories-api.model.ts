import { BasePagedQuery } from '../../core/models/paging/base-paged-query';
import { PageResult } from '../../core/models/paging/page-result';

/** Same limits as LicenseCategoryEntity.Constraints on the backend. */
export const LICENSE_CATEGORY_CONSTRAINTS = {
  nameMaxLength: 50,
  descriptionMaxLength: 300,
  minimumAgeMin: 16,
  minimumAgeMax: 24
} as const;

// === QUERIES (READ) ===

/**
 * Query parameters for GET /LicenseCategories
 * Corresponds to: ListLicenseCategoriesQuery.cs
 */
export class ListLicenseCategoriesRequest extends BasePagedQuery {
  /** part of the name */
  search?: string | null;
  /** true = enabled only, false = disabled only, null = all */
  isEnabled?: boolean | null;
}

/**
 * Response item for GET /LicenseCategories
 * Corresponds to: ListLicenseCategoriesQueryDto.cs
 */
export interface ListLicenseCategoriesQueryDto {
  id: number;
  name: string;
  description: string | null;
  /** Minimum candidate age for this category (16–24) */
  minimumAge: number;
  isEnabled: boolean;
}

export type ListLicenseCategoriesResponse = PageResult<ListLicenseCategoriesQueryDto>;

/**
 * Response for GET /LicenseCategories/{id}
 * Corresponds to: GetLicenseCategoryByIdQueryDto.cs
 */
export interface GetLicenseCategoryByIdQueryDto {
  id: number;
  name: string;
  description: string | null;
  /** Minimum candidate age for this category (16–24) */
  minimumAge: number;
  isEnabled: boolean;
}

// === COMMANDS (WRITE) ===

/**
 * Body for POST /LicenseCategories and PUT /LicenseCategories/{id} (Admin)
 * Corresponds to: CreateLicenseCategoryCommand.cs / UpdateLicenseCategoryCommand.cs
 */
export interface SaveLicenseCategoryCommand {
  name: string;
  description: string | null;
  /** Minimum candidate age for this category (16–24) */
  minimumAge: number;
  isEnabled: boolean;
}
