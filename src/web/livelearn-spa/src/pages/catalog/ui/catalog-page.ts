import {
  Component,
  effect,
  ElementRef,
  inject,
  linkedSignal,
  untracked,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { debounce, form, FormField, min } from '@angular/forms/signals';
import { MatChipListbox, MatChipListboxChange, MatChipOption } from '@angular/material/chips';
import { MatError, MatFormField, MatLabel, MatPrefix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatProgressBar } from '@angular/material/progress-bar';
import { ActivatedRoute, Router } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentSearch } from '@ng-icons/fluent-ui';
import { map } from 'rxjs';
import { CatalogFilter, CourseStore } from '@entities/course';
import { CourseGrid } from '@widgets/course-grid';
import { pageSizes, toCatalogFilter, toQueryParams } from '../lib/catalog-query-params';

interface SearchModel {
  query: string;
  // null while the field is empty
  maxPrice: number | null;
}

// Public course catalog: keyword search, category chips, max price and paging, all kept in the URL
// query so a filtered page can be shared, reloaded and navigated with back / forward.
@Component({
  selector: 'app-catalog-page',
  imports: [
    CourseGrid,
    FormField,
    MatChipListbox,
    MatChipOption,
    MatError,
    MatFormField,
    MatInput,
    MatLabel,
    MatPaginator,
    MatPrefix,
    MatProgressBar,
    NgIcon,
  ],
  providers: [CourseStore],
  viewProviders: [provideIcons({ fluentSearch })],
  templateUrl: './catalog-page.html',
  styleUrl: './catalog-page.scss',
})
export class CatalogPage {
  protected readonly store = inject(CourseStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly pageSizes = pageSizes;
  protected readonly filter = toSignal(this.route.queryParamMap.pipe(map(toCatalogFilter)), {
    requireSync: true,
  });

  // Follows the URL (back / forward, links); `equal` keeps the fields untouched when the URL only
  // echoes what was just typed.
  private readonly searchModel = linkedSignal<SearchModel>(
    () => ({ query: this.filter().query ?? '', maxPrice: this.filter().maxPrice ?? null }),
    { equal: (a, b) => a.query === b.query && a.maxPrice === b.maxPrice },
  );
  protected readonly searchForm = form(this.searchModel, (path) => {
    debounce(path.query, 300);
    debounce(path.maxPrice, 300);
    min(path.maxPrice, 0);
  });

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.loadCategories();
    this.store.loadCatalog(this.filter);

    // typed (debounced) search → URL; a new search starts again from page 1
    effect(() => {
      const { query, maxPrice } = this.searchModel();
      const current = untracked(this.filter);
      const next: CatalogFilter = {
        ...current,
        pageNumber: 1,
        query: query || undefined,
        maxPrice: maxPrice !== null && maxPrice > 0 ? maxPrice : undefined,
      };
      if (next.query === current.query && next.maxPrice === current.maxPrice) return;
      // replaceUrl: typing never adds history entries; chips and paging do
      void this.navigate(next, true);
    });

    // a page past the end (old link, courses removed since) → the last page instead of "no courses"
    effect(() => {
      const { pageNumber, pageSize } = untracked(this.filter);
      const lastPage = Math.ceil(this.store.totalCount() / pageSize);
      if (this.store.status() === 'loaded' && lastPage > 0 && pageNumber > lastPage) {
        void this.navigate({ ...untracked(this.filter), pageNumber: lastPage }, true);
      }
    });
  }

  protected onCategoryChange(event: MatChipListboxChange): void {
    // deselecting the active chip gives undefined: all categories
    const categoryId = (event.value as string | undefined) || undefined;
    void this.navigate({ ...this.filter(), categoryId, pageNumber: 1 });
  }

  protected async onPage(event: PageEvent): Promise<void> {
    await this.navigate({
      ...this.filter(),
      pageNumber: event.pageIndex + 1,
      pageSize: event.pageSize,
    });
    // the new page replaces the cards above the paginator: take focus and scroll back to the top
    this.heading().nativeElement.focus();
    this.heading().nativeElement.scrollIntoView();
  }

  protected retry(): void {
    this.store.loadCatalog(this.filter());
  }

  private navigate(filter: CatalogFilter, replaceUrl = false): Promise<boolean> {
    return this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams(filter),
      replaceUrl,
    });
  }
}
