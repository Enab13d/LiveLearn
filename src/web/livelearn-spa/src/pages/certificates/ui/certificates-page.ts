import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { Component, computed, DestroyRef, DOCUMENT, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderCellDef,
  MatHeaderRow,
  MatHeaderRowDef,
  MatRow,
  MatRowDef,
  MatTable,
} from '@angular/material/table';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentArrowDownload } from '@ng-icons/fluent-ui';
import { Certificate, CertificateApi, CertificateStore } from '@entities/certificate';
import { BreakpointService } from '@shared/lib';

// The signed-in student's certificates, newest first. Download asks for a fresh presigned link and
// opens it in this tab: the link saves certificate.pdf, so the page stays. On mobile the table
// becomes cards.
@Component({
  selector: 'app-certificates-page',
  imports: [
    DatePipe,
    MatButton,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatIconButton,
    MatProgressBar,
    MatRow,
    MatRowDef,
    MatTable,
    MatTooltip,
    NgTemplateOutlet,
    NgIcon,
    RouterLink,
  ],
  providers: [CertificateStore],
  viewProviders: [provideIcons({ fluentArrowDownload })],
  templateUrl: './certificates-page.html',
  styleUrl: './certificates-page.scss',
})
export class CertificatesPage {
  protected readonly store = inject(CertificateStore);
  private readonly api = inject(CertificateApi);
  private readonly location = inject(DOCUMENT).location;
  private readonly breakpoint = inject(BreakpointService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly asCards = computed(() => this.breakpoint.current() === 'mobile');
  protected readonly columns = ['courseTitle', 'issuedAt', 'actions'];
  protected readonly trackById = (_: number, certificate: Certificate) => certificate.id;

  // one download at a time; the failed one's course title
  protected readonly downloadingId = signal<string | null>(null);
  protected readonly downloadError = signal<string | null>(null);

  constructor() {
    this.store.loadMine();
  }

  protected retry(): void {
    this.store.loadMine();
  }

  protected download(certificate: Certificate): void {
    if (this.downloadingId()) return;
    this.downloadingId.set(certificate.id);
    this.downloadError.set(null);
    // a link arriving after the user left would start the download on another page
    this.api
      .getDownloadUrl(certificate.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (url) => {
          this.downloadingId.set(null);
          // Storage answers with the PDF as an attachment, so the page stays. Only a storage outage
          // or misconfiguration (an XML error has no attachment header) replaces the page.
          this.location.assign(url);
        },
        error: (error: unknown) => {
          console.error('Getting the certificate download link failed', error);
          this.downloadingId.set(null);
          this.downloadError.set(certificate.courseTitle);
        },
      });
  }
}
