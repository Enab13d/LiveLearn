import { Component, computed, inject, signal, viewChild } from '@angular/core';
import {
  FieldTree,
  form,
  FormField,
  maxLength,
  min,
  required,
  validate,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatError, MatFormField, MatHint, MatLabel, MatPrefix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatOption, MatSelect } from '@angular/material/select';
import { MatStep, MatStepper, MatStepperIcon, MatStepperIntl, MatStepperPrevious } from '@angular/material/stepper';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentCheckmark, fluentEdit } from '@ng-icons/fluent-ui';
import { CoursePricePipe, CourseStore } from '@entities/course';
import { BreakpointService, notBlank } from '@shared/lib';
import { CreateCourseStore } from '../model/create-course.store';
import { CourseThumbnailUpload } from './course-thumbnail-upload';

interface CourseDraft {
  title: string;
  description: string;
  categoryId: string;
  // null while the field is empty
  price: number | null;
}

// Catalog's limits (UpdateCourseCommandValidator) and its price column (2 decimals)
const titleMaxLength = 128;
const descriptionMaxLength = 2048;
const minimumPaidPrice = 0.5;

// Details → pricing → review, each step checked before the next one opens. Creating the course
// swaps the stepper for the optional thumbnail upload, which needs the course id; from there the
// author goes on to the course manager.
@Component({
  selector: 'app-create-course-wizard',
  imports: [
    CoursePricePipe,
    CourseThumbnailUpload,
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatInput,
    MatLabel,
    MatOption,
    MatPrefix,
    MatProgressBar,
    MatSelect,
    MatStep,
    MatStepper,
    MatStepperIcon,
    MatStepperPrevious,
    NgIcon,
  ],
  providers: [CourseStore, CreateCourseStore],
  viewProviders: [provideIcons({ fluentCheckmark, fluentEdit })],
  templateUrl: './create-course-wizard.html',
  styleUrl: './create-course-wizard.scss',
})
export class CreateCourseWizard {
  protected readonly store = inject(CreateCourseStore);
  // only for the categories
  protected readonly courseStore = inject(CourseStore);
  protected readonly stepperIntl = inject(MatStepperIntl);
  private readonly breakpoint = inject(BreakpointService);

  protected readonly titleMaxLength = titleMaxLength;
  protected readonly descriptionMaxLength = descriptionMaxLength;
  protected readonly orientation = computed(() =>
    this.breakpoint.current() === 'mobile' ? 'vertical' : 'horizontal',
  );

  private readonly draft = signal<CourseDraft>({
    title: '',
    description: '',
    categoryId: '',
    price: null,
  });
  protected readonly courseForm = form(this.draft, (path) => {
    required(path.title, { message: 'Enter a title' });
    notBlank(path.title, 'Enter a title');
    maxLength(path.title, titleMaxLength, {
      message: `Use at most ${titleMaxLength} characters`,
    });
    required(path.description, { message: 'Enter a description' });
    notBlank(path.description, 'Enter a description');
    maxLength(path.description, descriptionMaxLength, {
      message: `Use at most ${descriptionMaxLength} characters`,
    });
    required(path.categoryId, { message: 'Choose a category' });
    required(path.price, { message: 'Enter a price, or 0 for a free course' });
    min(path.price, 0, { message: 'Enter 0 or more' });
    // Catalog's Course.MinimumPaidPrice: Stripe's minimum USD charge
    validate(path.price, ({ value }) => {
      const price = value();
      return price !== null && price > 0 && price < minimumPaidPrice
        ? {
            kind: 'minimumPaidPrice',
            message: `A paid course costs at least $${minimumPaidPrice.toFixed(2)}`,
          }
        : undefined;
    });
    validate(path.price, ({ value }) => {
      const price = value();
      // via the decimal string: price * 100 isn't exact in floating point (19.99 * 100 = 1998.99…)
      return price !== null && Number(price.toFixed(2)) !== price
        ? { kind: 'cents', message: 'Use at most 2 decimal places' }
        : undefined;
    });
  });

  private readonly detailsFields = [
    this.courseForm.title,
    this.courseForm.description,
    this.courseForm.categoryId,
  ];
  private readonly pricingFields = [this.courseForm.price];
  protected readonly detailsValid = computed(() => this.allValid(this.detailsFields));
  protected readonly pricingValid = computed(() => this.allValid(this.pricingFields));

  protected readonly categoryName = computed(
    () => this.courseStore.categories().find((c) => c.id === this.draft().categoryId)?.name ?? '',
  );
  protected readonly review = this.draft.asReadonly();
  // a number input with text the browser can't parse gives a 'parse' error without a message
  protected readonly priceError = computed(() => {
    const error = this.courseForm.price().errors()[0];
    return error?.message ?? (error?.kind === 'parse' ? 'Enter a number' : '');
  });

  private readonly stepper = viewChild(MatStepper);

  constructor() {
    this.courseStore.loadCategories();
  }

  protected nextFromDetails(): void {
    this.next(this.detailsFields);
  }

  protected nextFromPricing(): void {
    this.next(this.pricingFields);
  }

  protected createCourse(): void {
    const { title, description, categoryId, price } = this.draft();
    this.store.create({
      title: title.trim(),
      description: description.trim(),
      categoryId,
      price: price ?? 0,
    });
  }

  // An invalid step shows its errors and puts focus on the first one instead of moving on.
  private next(fields: readonly FieldTree<unknown>[]): void {
    const firstInvalid = fields.find((field) => field().invalid());
    if (firstInvalid) {
      fields.forEach((field) => field().markAsTouched());
      firstInvalid().focusBoundControl();
      return;
    }
    this.stepper()?.next();
  }

  private allValid(fields: readonly FieldTree<unknown>[]): boolean {
    return fields.every((field) => field().valid());
  }
}
