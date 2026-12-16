// One entry of the left nav. Icons are ng-icons names; the caller registers them with provideIcons.
export interface NavItem {
  label: string;
  route: string;
  icon: string;
  // Filled variant shown while the route is active.
  activeIcon: string;
  // a count shown on the icon (e.g. cart items); hidden when 0 or absent
  badge?: number;
}
