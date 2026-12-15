import { Component, computed, input, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { CatalogCourse, CourseCard } from '@entities/course';

// Placeholder cards while a page loads: enough to fill a laptop-wide screen.
const skeletonCount = 8;

// Responsive grid of course cards with its loading, empty and error states. While a page loads,
// skeletons replace the previous page's cards, so a failed load never shows stale results.
@Component({
  selector: 'app-course-grid',
  imports: [CourseCard, MatButton],
  template: `
    <!-- always rendered, so screen readers announce each change; the error uses role="alert" -->
    <p class="cdk-visually-hidden" role="status">{{ announcement() }}</p>
    @switch (status()) {
      @case ('error') {
        <div class="message" role="alert">
          <p>We couldn't load the courses.</p>
          <button matButton="outlined" type="button" (click)="retry.emit()">Try again</button>
        </div>
      }
      @case ('loaded') {
        @if (courses().length === 0) {
          <p class="message">No courses match your search.</p>
        } @else {
          <ul class="grid">
            @for (course of courses(); track course.id) {
              <li><app-course-card [course]="course" /></li>
            }
          </ul>
        }
      }
      @default {
        <ul class="grid" aria-busy="true" aria-label="Loading courses">
          @for (i of skeletons; track i) {
            <li class="skeleton" aria-hidden="true"></li>
          }
        </ul>
      }
    }
  `,
  styleUrl: './course-grid.scss',
})
export class CourseGrid {
  readonly courses = input.required<readonly CatalogCourse[]>();
  readonly status = input.required<'idle' | 'loading' | 'loaded' | 'error'>();
  readonly retry = output();

  protected readonly announcement = computed(() => {
    switch (this.status()) {
      case 'loaded': {
        const count = this.courses().length;
        if (count === 0) return 'No courses match your search.';
        return count === 1 ? '1 course shown' : `${count} courses shown`;
      }
      case 'error':
        return '';
      default:
        return 'Loading courses';
    }
  });

  protected readonly skeletons = Array.from({ length: skeletonCount }, (_, i) => i);
}
