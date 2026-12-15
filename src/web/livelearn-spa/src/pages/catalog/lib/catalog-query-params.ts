import { Params, ParamMap } from '@angular/router';
import { CatalogFilter } from '@entities/course';

export const pageSizes = [10, 20, 50];
const defaultPageSize = 20;

// The catalog's state in the URL query: ?q=&category=&maxPrice=&page=&size=. Defaults are left out,
// and anything invalid (hand-edited URL) falls back to the default instead of an API error.
export function toCatalogFilter(params: ParamMap): CatalogFilter {
  const page = Number(params.get('page'));
  const size = Number(params.get('size'));
  const maxPrice = Number(params.get('maxPrice'));
  return {
    pageNumber: Number.isInteger(page) && page >= 1 ? page : 1,
    pageSize: pageSizes.includes(size) ? size : defaultPageSize,
    query: params.get('q') || undefined,
    categoryId: params.get('category') || undefined,
    maxPrice: maxPrice > 0 ? maxPrice : undefined,
  };
}

// null removes the parameter from the URL
export function toQueryParams(filter: CatalogFilter): Params {
  return {
    q: filter.query || null,
    category: filter.categoryId || null,
    maxPrice: filter.maxPrice || null,
    page: filter.pageNumber > 1 ? filter.pageNumber : null,
    size: filter.pageSize !== defaultPageSize ? filter.pageSize : null,
  };
}
