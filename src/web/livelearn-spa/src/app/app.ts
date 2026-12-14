import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AppShell, NavItem } from '@widgets/app-shell';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, AppShell],
  template: `
    <app-shell [navItems]="navItems">
      <router-outlet />
    </app-shell>
  `,
})
export class App {
  // Filled with the pages when the lazy routes are added (US-FE01 point 4).
  protected readonly navItems: readonly NavItem[] = [];
}
