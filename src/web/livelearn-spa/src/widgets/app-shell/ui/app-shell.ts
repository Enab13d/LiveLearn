import { computed, Component, inject, input, linkedSignal } from '@angular/core';
import { MatBadge } from '@angular/material/badge';
import { MatIconButton } from '@angular/material/button';
import { MatListItem, MatListItemIcon, MatListItemTitle, MatNavList } from '@angular/material/list';
import { MatSidenav, MatSidenavContainer, MatSidenavContent } from '@angular/material/sidenav';
import { MatToolbar } from '@angular/material/toolbar';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentNavigation } from '@ng-icons/fluent-ui';
import { BreakpointService } from '@shared/lib';
import { NavItem } from '../model/nav-item';

// Header + collapsible left nav + content. Mobile: overlay nav, closed by default. Tablet: icon
// rail. Laptop and wider: full nav. The header button opens the overlay or toggles rail / full.
// Without `showNav` there is no nav and no nav button.
// Content marked `appHeaderEnd` goes to the header's right end; everything else to the content area.
@Component({
  selector: 'app-shell',
  imports: [
    MatBadge,
    MatToolbar,
    MatIconButton,
    MatSidenavContainer,
    MatSidenav,
    MatSidenavContent,
    MatNavList,
    MatListItem,
    MatListItemIcon,
    MatListItemTitle,
    MatTooltip,
    RouterLink,
    RouterLinkActive,
    NgIcon,
  ],
  viewProviders: [provideIcons({ fluentNavigation })],
  templateUrl: './app-shell.html',
  styleUrl: './app-shell.scss',
})
export class AppShell {
  readonly navItems = input.required<readonly NavItem[]>();
  /** Off for signed-out visitors: header and content only. */
  readonly showNav = input(true);

  private readonly breakpoint = inject(BreakpointService).current;

  protected readonly isMobile = computed(() => this.breakpoint() === 'mobile');
  protected readonly mode = computed(() => (this.isMobile() ? 'over' : 'side'));

  // Reset whenever the viewport range changes: the overlay closes, tablet starts as a rail.
  private readonly overlayOpen = linkedSignal({
    source: this.breakpoint,
    computation: () => false,
  });
  protected readonly isRail = linkedSignal(() => this.breakpoint() === 'tablet');

  protected readonly opened = computed(() => !this.isMobile() || this.overlayOpen());
  protected readonly navExpanded = computed(() =>
    this.isMobile() ? this.overlayOpen() : !this.isRail(),
  );
  protected readonly railLabels = computed(() => this.isRail() && !this.isMobile());

  protected toggleNav(): void {
    if (this.isMobile()) {
      this.overlayOpen.update((open) => !open);
    } else {
      this.isRail.update((rail) => !rail);
    }
  }

  // The overlay closes itself on backdrop click / Escape; keep the signal in step. The side nav
  // has disableClose: Escape would close it too, out of step with `opened`, with no way back.
  protected onOpenedChange(opened: boolean): void {
    if (this.isMobile()) this.overlayOpen.set(opened);
  }

  // the badge is drawn on a hidden icon, so its count goes into the link's name: "Cart (2)"
  protected accessibleLabel(item: NavItem): string {
    return item.badge ? `${item.label} (${item.badge})` : item.label;
  }

  protected onNavigate(): void {
    if (this.isMobile()) this.overlayOpen.set(false);
  }
}
