import { DOCUMENT } from '@angular/common';
import {
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  untracked,
  viewChild,
} from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { RefundError, RefundLineStore } from '../model/refund-line.store';
import { RefundReasonDialogData } from '../model/refund-reason-dialog-data';
import { RefundReasonDialog } from './refund-reason-dialog';

const errorText: Record<RefundError, string> = {
  windowClosed: 'The refund window of this order has closed.',
  alreadyRequested: 'A refund of this course was already requested.',
  notEnrolled: 'This course can be refunded once your access to it is active.',
  notPaid: "This order isn't paid yet.",
  refundFailed: "We couldn't request the refund. Try again.",
};

// Refund for one course of an order: shown while Payment would refund it, asks for a reason, then
// says the refund was requested. The money and access follow once Stripe has returned it.
@Component({
  selector: 'app-refund-line-button',
  imports: [MatButton],
  template: `
    @if (showNote()) {
      <span #requestedNote class="note" tabindex="-1">Refund requested</span>
    } @else if (showButton()) {
      <button
        matButton="outlined"
        class="touch-target"
        type="button"
        disabledInteractive
        [disabled]="refund.refundStatus() === 'loading'"
        [attr.aria-label]="label()"
        (click)="askReason()"
      >
        {{ requesting() ? 'Requesting refund…' : 'Refund' }}
      </button>
    }
    @if (error(); as error) {
      <p #errorNote class="error" role="alert" tabindex="-1">{{ error }}</p>
    }
  `,
  styles: `
    :host {
      display: grid;
      justify-items: start;
      gap: var(--app-space-1);
    }

    .note {
      font: var(--mat-sys-body-medium);
      color: var(--mat-sys-on-surface-variant);
    }

    .error {
      margin: 0;
      font: var(--mat-sys-body-medium);
      color: var(--mat-sys-error);
    }

    .touch-target {
      min-height: var(--app-touch-target);
    }
  `,
})
export class RefundLineButton {
  readonly orderId = input.required<string>();
  readonly lineId = input.required<string>();
  // null while Catalog's title isn't known
  readonly courseTitle = input.required<string | null>();

  protected readonly refund = inject(RefundLineStore);
  private readonly dialog = inject(MatDialog);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly document = inject(DOCUMENT);

  private readonly isThisLine = computed(() => this.refund.refundLineId() === this.lineId());
  protected readonly requesting = computed(
    () => this.isThisLine() && this.refund.refundStatus() === 'loading',
  );
  // accepted, while Payment's facts are still being re-read
  private readonly justRequested = computed(
    () => this.isThisLine() && this.refund.refundStatus() === 'loaded',
  );
  protected readonly showNote = computed(
    () => this.justRequested() || this.refund.isRefundRequested(this.lineId()),
  );
  protected readonly showButton = computed(
    () => !this.showNote() && this.refund.canRefund(this.lineId()),
  );
  // the visible text, with the course it refunds
  protected readonly label = computed(() => {
    const course = this.courseTitle() ?? 'this course';
    return this.requesting() ? `Requesting refund of ${course}` : `Refund ${course}`;
  });
  protected readonly error = computed(() => {
    const refundError = this.refund.refundError();
    return this.isThisLine() && refundError ? errorText[refundError] : null;
  });

  private readonly requestedNote = viewChild<ElementRef<HTMLElement>>('requestedNote');
  private readonly errorNote = viewChild<ElementRef<HTMLElement>>('errorNote');

  constructor() {
    // Once this line's request settles and its Refund button is gone (accepted, or refused and the
    // line no longer refundable), continue from what replaced it. Only when focus was lost with
    // the button, so a later reload doesn't take it from elsewhere.
    effect(() => {
      const status = this.refund.refundStatus();
      const settled = this.isThisLine() && (status === 'loaded' || status === 'error');
      if (!settled || this.showButton()) return;
      const target = this.requestedNote() ?? this.errorNote();
      if (!target) return;
      untracked(() => {
        const active = this.document.activeElement;
        if (active === this.document.body || this.host.nativeElement.contains(active)) {
          target.nativeElement.focus();
        }
      });
    });
  }

  protected askReason(): void {
    if (this.refund.refundStatus() === 'loading') return;
    this.dialog
      .open<RefundReasonDialog, RefundReasonDialogData, string>(RefundReasonDialog, {
        data: { courseTitle: this.courseTitle() },
        width: 'var(--app-form-max-width)',
      })
      .afterClosed()
      .subscribe((reason) => {
        if (reason) {
          this.refund.refund({ orderId: this.orderId(), lineId: this.lineId(), reason });
        }
      });
  }
}
