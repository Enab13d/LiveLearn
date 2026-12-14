import { Routes } from '@angular/router';

// Every page is lazy-loaded. Guards come with US-FE02.
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'courses' },
  {
    path: 'courses',
    title: 'Course catalog',
    loadComponent: () => import('@pages/catalog').then((m) => m.CatalogPage),
  },
  {
    path: 'courses/:courseId',
    title: 'Course',
    loadComponent: () => import('@pages/course-detail').then((m) => m.CourseDetailPage),
  },
  {
    path: 'cart',
    title: 'Cart',
    loadComponent: () => import('@pages/cart').then((m) => m.CartPage),
  },
  // Stripe Checkout redirects here (Payment's Stripe:CheckoutSuccessUrl / CheckoutCancelUrl).
  {
    path: 'checkout/success',
    title: 'Payment received',
    loadComponent: () => import('@pages/checkout-success').then((m) => m.CheckoutSuccessPage),
  },
  { path: 'checkout/cancel', redirectTo: 'cart' },
  {
    path: 'orders',
    title: 'Orders',
    loadComponent: () => import('@pages/orders').then((m) => m.OrdersPage),
  },
  {
    path: 'learn/:courseId',
    title: 'Learn',
    loadComponent: () => import('@pages/learn').then((m) => m.LearnPage),
  },
  {
    path: 'live/:sessionId',
    title: 'Live session',
    loadComponent: () => import('@pages/live').then((m) => m.LivePage),
  },
  {
    path: 'certificates',
    title: 'Certificates',
    loadComponent: () => import('@pages/certificates').then((m) => m.CertificatesPage),
  },
  {
    path: 'author/dashboard',
    title: 'Dashboard',
    loadComponent: () => import('@pages/dashboard').then((m) => m.DashboardPage),
  },
  {
    path: 'author/courses/:courseId/live',
    title: 'Host a live session',
    loadComponent: () => import('@pages/host-live').then((m) => m.HostLivePage),
  },
  // Stripe payout onboarding redirects here (Payment's Stripe:PayoutOnboardingReturnUrl / RefreshUrl).
  {
    path: 'payouts/return',
    title: 'Payout setup',
    loadComponent: () => import('@pages/payout-return').then((m) => m.PayoutReturnPage),
  },
  {
    path: 'payouts/refresh',
    title: 'Payout setup',
    loadComponent: () => import('@pages/payout-refresh').then((m) => m.PayoutRefreshPage),
  },
  // Keycloak redirects here after login (authConfig.callbackPath).
  {
    path: 'auth/callback',
    title: 'Signing in',
    loadComponent: () => import('@pages/auth-callback').then((m) => m.AuthCallbackPage),
  },
  {
    path: '**',
    title: 'Page not found',
    loadComponent: () => import('@pages/not-found').then((m) => m.NotFoundPage),
  },
];
