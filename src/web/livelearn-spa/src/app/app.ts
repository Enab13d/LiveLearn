import { Component, computed, effect, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { provideIcons } from '@ng-icons/core';
import {
  fluentBoard,
  fluentCart,
  fluentCertificate,
  fluentClipboardTask,
  fluentHatGraduation,
  fluentLibrary,
  fluentReceipt,
} from '@ng-icons/fluent-ui';
import {
  fluentBoardFilled,
  fluentCartFilled,
  fluentCertificateFilled,
  fluentClipboardTaskFilled,
  fluentHatGraduationFilled,
  fluentLibraryFilled,
  fluentReceiptFilled,
} from '@ng-icons/fluent-ui/filled';
import { CartStore } from '@entities/cart';
import { NotificationStore } from '@entities/notification';
import { SessionService } from '@entities/session';
import { UserMenu } from '@features/auth';
import { AppModeService, ModeSwitch } from '@features/switch-mode';
import { AppShell, NavItem } from '@widgets/app-shell';
import { NotificationBell } from '@widgets/notification-bell';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, AppShell, ModeSwitch, NotificationBell, UserMenu],
  viewProviders: [
    provideIcons({
      fluentLibrary,
      fluentLibraryFilled,
      fluentHatGraduation,
      fluentHatGraduationFilled,
      fluentCart,
      fluentCartFilled,
      fluentReceipt,
      fluentReceiptFilled,
      fluentCertificate,
      fluentCertificateFilled,
      fluentBoard,
      fluentBoardFilled,
      fluentClipboardTask,
      fluentClipboardTaskFilled,
    }),
  ],
  template: `
    <app-shell [navItems]="navItems()" [showNav]="isAuthenticated()">
      <app-mode-switch appHeaderEnd />
      <app-notification-bell appHeaderEnd />
      <app-user-menu appHeaderEnd />
      <router-outlet />
    </app-shell>
  `,
})
export class App {
  private readonly mode = inject(AppModeService).mode;
  private readonly cart = inject(CartStore);
  private readonly notifications = inject(NotificationStore);
  protected readonly isAuthenticated = inject(SessionService).isAuthenticated;

  protected readonly navItems = computed(() =>
    this.mode() === 'author'
      ? authorNav
      : learnerNav.map((item) =>
          item.route === '/cart' ? { ...item, badge: this.cart.count() } : item,
        ),
  );

  constructor() {
    // the cart and notifications belong to the signed-in user: load them on sign-in, drop them on
    // sign-out (the notification hub stops by itself)
    effect(() => {
      if (this.isAuthenticated()) {
        this.cart.load();
        this.notifications.connect();
      } else {
        this.cart.reset();
        this.notifications.reset();
      }
    });
  }
}

const learnerNav: readonly NavItem[] = [
  {
    label: 'Catalog',
    route: '/courses',
    icon: 'fluentLibrary',
    activeIcon: 'fluentLibraryFilled',
  },
  {
    label: 'My learning',
    route: '/my-learning',
    icon: 'fluentHatGraduation',
    activeIcon: 'fluentHatGraduationFilled',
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
  {
    label: 'Tasks',
    route: '/author/tasks',
    icon: 'fluentClipboardTask',
    activeIcon: 'fluentClipboardTaskFilled',
  },
];
