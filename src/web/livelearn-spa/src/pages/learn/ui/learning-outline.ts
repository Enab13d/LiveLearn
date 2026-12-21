import { NgTemplateOutlet } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  fluentCircle,
  fluentClipboardTask,
  fluentDocumentText,
  fluentQuizNew,
  fluentVideo,
} from '@ng-icons/fluent-ui';
import { fluentCheckmarkCircleFilled } from '@ng-icons/fluent-ui/filled';
import { LearningOutline } from '@entities/course';

// The learn page's sidebar: sections with their lectures and quizzes (links that select the item)
// and homework (listed only, until submit-homework). A learner sees a check per completed item; the
// owner's preview has none. Which items to show is the page's decision.
@Component({
  selector: 'app-learning-outline',
  imports: [NgIcon, NgTemplateOutlet, RouterLink],
  viewProviders: [
    provideIcons({
      fluentCheckmarkCircleFilled,
      fluentCircle,
      fluentClipboardTask,
      fluentDocumentText,
      fluentQuizNew,
      fluentVideo,
    }),
  ],
  template: `
    @for (section of outline().sections; track section.id) {
      <section class="section" [attr.aria-labelledby]="'section-' + section.id">
        <h2 class="section-title" [id]="'section-' + section.id">{{ section.title }}</h2>
        <ul class="items">
          @for (lecture of section.lectures; track lecture.id) {
            <li>
              <a
                class="item"
                [routerLink]="[]"
                [queryParams]="{ lecture: lecture.id }"
                [attr.aria-current]="lecture.id === selectedLectureId() ? 'page' : null"
                (click)="navigate.emit()"
              >
                <ng-icon
                  class="type"
                  [name]="lecture.type === 'Video' ? 'fluentVideo' : 'fluentDocumentText'"
                  aria-hidden="true"
                />
                <span class="title">{{ lecture.title }}</span>
                <span class="cdk-visually-hidden">
                  ({{ lecture.type === 'Video' ? 'video' : 'article'
                  }}{{ isCompleted(lecture.id) ? ', completed' : '' }})
                </span>
                @if (completedItemIds()) {
                  <ng-icon
                    class="check"
                    [class.done]="isCompleted(lecture.id)"
                    [name]="
                      isCompleted(lecture.id) ? 'fluentCheckmarkCircleFilled' : 'fluentCircle'
                    "
                    aria-hidden="true"
                  />
                }
              </a>
            </li>
          }
          @for (task of section.tasks; track task.id) {
            <li>
              @if (task.type === 'Quiz') {
                <a
                  class="item"
                  [routerLink]="[]"
                  [queryParams]="{ task: task.id }"
                  [attr.aria-current]="task.id === selectedTaskId() ? 'page' : null"
                  (click)="navigate.emit()"
                >
                  <ng-container *ngTemplateOutlet="taskBody; context: { $implicit: task }" />
                </a>
              } @else {
                <div class="item task">
                  <ng-container *ngTemplateOutlet="taskBody; context: { $implicit: task }" />
                </div>
              }
            </li>
          }
        </ul>
      </section>
    }

    <ng-template #taskBody let-task>
      <ng-icon
        class="type"
        [name]="task.type === 'Quiz' ? 'fluentQuizNew' : 'fluentClipboardTask'"
        aria-hidden="true"
      />
      <span class="title">{{ task.type }}</span>
      @if (isCompleted(task.id)) {
        <span class="cdk-visually-hidden">(completed)</span>
      }
      @if (completedItemIds()) {
        <ng-icon
          class="check"
          [class.done]="isCompleted(task.id)"
          [name]="isCompleted(task.id) ? 'fluentCheckmarkCircleFilled' : 'fluentCircle'"
          aria-hidden="true"
        />
      }
    </ng-template>
  `,
  styleUrl: './learning-outline.scss',
})
export class LearningOutlineNav {
  readonly outline = input.required<LearningOutline>();
  // null in the owner's preview: no enrollment, so no checks
  readonly completedItemIds = input.required<ReadonlySet<string> | null>();
  readonly selectedLectureId = input.required<string | null>();
  readonly selectedTaskId = input.required<string | null>();
  // a lecture or quiz link was followed, also when it's the one already shown
  readonly navigate = output();

  protected isCompleted(itemId: string): boolean {
    return this.completedItemIds()?.has(itemId) ?? false;
  }
}
