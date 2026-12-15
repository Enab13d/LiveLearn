import { Component, input } from '@angular/core';
import { MatCard } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentImage } from '@ng-icons/fluent-ui';
import { CatalogCourse } from '../model/course';
import { CoursePricePipe } from './course-price.pipe';

// One catalog course; the title links to its detail page and the link covers the whole card.
@Component({
  selector: 'app-course-card',
  imports: [MatCard, RouterLink, CoursePricePipe, NgIcon],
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
        <span class="price">{{ course().price | coursePrice }}</span>
      </div>
    </mat-card>
  `,
  styleUrl: './course-card.scss',
})
export class CourseCard {
  readonly course = input.required<CatalogCourse>();
}
