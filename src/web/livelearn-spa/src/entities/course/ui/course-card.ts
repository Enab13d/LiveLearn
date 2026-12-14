import { CurrencyPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { MatCard } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentImage } from '@ng-icons/fluent-ui';
import { CatalogCourse } from '../model/course';

// One catalog course; the title links to its detail page and the link covers the whole card.
@Component({
  selector: 'app-course-card',
  imports: [MatCard, RouterLink, CurrencyPipe, NgIcon],
  viewProviders: [provideIcons({ fluentImage })],
  template: `
    <mat-card appearance="outlined" class="card">
      @if (course().thumbnailUrl; as thumbnailUrl) {
        <img class="thumbnail" [src]="thumbnailUrl" alt="" loading="lazy" />
      } @else {
        <div class="thumbnail placeholder">
          <ng-icon name="fluentImage" aria-hidden="true" />
        </div>
      }
      <div class="body">
        <a class="title" [routerLink]="['/courses', course().id]">{{ course().title }}</a>
        <span class="price">
          @if (isFree()) {
            Free
          } @else {
            {{ course().price | currency: 'USD' }}
          }
        </span>
      </div>
    </mat-card>
  `,
  styleUrl: './course-card.scss',
})
export class CourseCard {
  readonly course = input.required<CatalogCourse>();

  protected readonly isFree = computed(() => this.course().price === 0);
}
