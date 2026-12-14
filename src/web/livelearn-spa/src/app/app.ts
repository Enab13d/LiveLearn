import { Component, computed, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { provideIcons } from '@ng-icons/core';
import {
  fluentBoard,
  fluentCart,
  fluentCertificate,
  fluentLibrary,
  fluentReceipt,
} from '@ng-icons/fluent-ui';
import {
  fluentBoardFilled,
  fluentCartFilled,
  fluentCertificateFilled,
  fluentLibraryFilled,
  fluentReceiptFilled,
} from '@ng-icons/fluent-ui/filled';
import { UserMenu } from '@features/auth';
import { AppModeService, ModeSwitch } from '@features/switch-mode';
import { AppShell, NavItem } from '@widgets/app-shell';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, AppShell, ModeSwitch, UserMenu],
  viewProviders: [
    provideIcons({
      fluentLibrary,
      fluentLibraryFilled,
      fluentCart,
      fluentCartFilled,
      fluentReceipt,
      fluentReceiptFilled,
      fluentCertificate,
      fluentCertificateFilled,
      fluentBoard,
      fluentBoardFilled,
    }),
  ],
  template: `
    <app-shell [navItems]="navItems()">
      <app-mode-switch appHeaderEnd />
      <app-user-menu appHeaderEnd />
      <router-outlet />
    </app-shell>
  `,
})
export class App {
  private readonly mode = inject(AppModeService).mode;

  protected readonly navItems = computed(() => (this.mode() === 'author' ? authorNav : learnerNav));
}

const learnerNav: readonly NavItem[] = [
  {
    label: 'Catalog',
    route: '/courses',
    icon: 'fluentLibrary',
    activeIcon: 'fluentLibraryFilled',
  },
  { label: 'Cart', route: '/cart', icon: 'fluentCart', activeIcon: 'fluentCartFilled' },
  { label: 'Orders', route: '/orders', icon: 'fluentReceipt', activeIcon: 'fluentReceiptFilled' },
  {
    label: 'Certificates',
    route: '/certificates',
    icon: 'fluentCertificate',
    activeIcon: 'fluentCertificateFilled',
  },
];

const authorNav: readonly NavItem[] = [
  {
    label: 'Dashboard',
    route: '/author/dashboard',
    icon: 'fluentBoard',
    activeIcon: 'fluentBoardFilled',
  },
];
