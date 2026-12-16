import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';
import { CourseManager } from '@widgets/course-manager';

// The author's view of one course: its structure and publishing.
@Component({
  selector: 'app-course-manager-page',
  imports: [CourseManager],
  template: `<app-course-manager [courseId]="courseId()" />`,
})
export class CourseManagerPage {
  private readonly route = inject(ActivatedRoute);

  protected readonly courseId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('courseId') ?? '')),
    { requireSync: true },
  );
}
