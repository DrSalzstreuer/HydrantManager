import type { QueryParamValue } from '@core/utils';

export const FilterOperator = {
  IsLessThan: 0,
  IsLessThanOrEqualTo: 1,
  IsEqualTo: 2,
  IsNotEqualTo: 3,
  IsGreaterThanOrEqualTo: 4,
  IsGreaterThan: 5,
  StartsWith: 6,
  EndsWith: 7,
  Contains: 8,
  IsContainedIn: 9,
  DoesNotContain: 10,
  IsNull: 11,
  IsNotNull: 12,
  IsEmpty: 13,
  IsNotEmpty: 14,
  IsNullOrEmpty: 15,
  IsNotNullOrEmpty: 16
} as const;

export type FilterOperator = (typeof FilterOperator)[keyof typeof FilterOperator];

export const ListSortDirection = {
  Ascending: 0,
  Descending: 1
} as const;

export type ListSortDirection = (typeof ListSortDirection)[keyof typeof ListSortDirection];

export const FilterCompositionLogicalOperator = {
  And: 0,
  Or: 1
} as const;

export type FilterCompositionLogicalOperator =
  (typeof FilterCompositionLogicalOperator)[keyof typeof FilterCompositionLogicalOperator];

export interface FilterDescriptor {
  member: string;
  memberType?: string | null;
  operator: FilterOperator;
  value?: unknown;
  convertedValue?: unknown;
}

export interface CompositeFilterDescriptor {
  logicalOperator: FilterCompositionLogicalOperator;
  filterDescriptors: Array<FilterDescriptor | CompositeFilterDescriptor>;
}

export interface SortDescriptor {
  member: string;
  sortDirection: ListSortDirection;
}

export interface AggregateFunction {
  aggregateMethodName: string;
  caption?: string;
  sourceField?: string;
  functionName?: string;
  memberType?: string | null;
  resultFormatString?: string;
}

export interface GroupDescriptor {
  member: string;
  sortDirection: ListSortDirection;
  memberType?: string | null;
  displayContent?: unknown;
  aggregateFunctions?: AggregateFunction[];
}

export interface AggregateDescriptor {
  member: string;
  aggregates: AggregateFunction[];
}

export interface AggregateResult {
  value: unknown;
  member: string;
  formattedValue?: unknown;
  itemCount: number;
  caption?: string;
  functionName: string;
  aggregateMethodName: string;
}

export interface AggregateFunctionsGroup<TItem = unknown> {
  key: unknown;
  member?: string;
  itemCount: number;
  hasSubgroups: boolean;
  items: TItem[];
  subgroups?: Array<AggregateFunctionsGroup<TItem>>;
  aggregates?: Record<string, unknown>;
  aggregateFunctionsProjection?: unknown;
}

export interface DataSourceRequest {
  skip?: number;
  page?: number;
  pageSize?: number;
  sorts?: SortDescriptor[];
  filters?: Array<FilterDescriptor | CompositeFilterDescriptor>;
  groups?: GroupDescriptor[];
  aggregates?: AggregateDescriptor[];
  groupPaging?: boolean;
}

export interface DataSourceResult<TItem> {
  data: TItem[];
  total: number;
  aggregateResults?: AggregateResult[];
  errors?: unknown;
}

export function isCompositeFilterDescriptor(
  descriptor: FilterDescriptor | CompositeFilterDescriptor
): descriptor is CompositeFilterDescriptor {
  return 'filterDescriptors' in descriptor;
}

/**
 * Serialisiert ein Telerik DataSourceRequest fuer optionale GET-Query-Endpunkte.
 */
export function toDataSourceQueryParams(
  request: DataSourceRequest
): Record<string, QueryParamValue> {
  const params: Record<string, QueryParamValue> = {};

  if (request.page !== undefined) {
    params.page = request.page;
  }
  if (request.pageSize !== undefined) {
    params.pageSize = request.pageSize;
  }
  if (request.skip !== undefined) {
    params.skip = request.skip;
  }
  if (request.groupPaging !== undefined) {
    params.groupPaging = request.groupPaging;
  }
  if (request.sorts && request.sorts.length > 0) {
    params.sort = request.sorts
      .map(
        (sort) =>
          `${sort.member}-${sort.sortDirection === ListSortDirection.Descending ? 'desc' : 'asc'}`
      )
      .join('~');
  }
  if (request.filters && request.filters.length > 0) {
    params.filters = JSON.stringify(request.filters);
  }
  if (request.groups && request.groups.length > 0) {
    params.groups = JSON.stringify(request.groups);
  }
  if (request.aggregates && request.aggregates.length > 0) {
    params.aggregates = JSON.stringify(request.aggregates);
  }

  return params;
}
