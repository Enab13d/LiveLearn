import { Routes } from '@angular/router';
import { authGuard, onlyAnonymousGuard } from '@features/auth';

// Every page is lazy-loaded. The landing page, catalog and course detail are public; every other page needs sign-in.
export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canMatch: [onlyAnonymousGuard],
    title: 'LiveLearn',
    loadComponent: () => import('@pages/home').then((m) => m.HomePage),
  },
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
    canMatch: [authGuard],
    title: 'Cart',
    loadComponent: () => import('@pages/cart').then((m) => m.CartPage),
  },
  // Stripe Checkout redirects here (Payment's Stripe:CheckoutSuccessUrl / CheckoutCancelUrl).
  {
    path: 'checkout/success',
    canMatch: [authGuard],
    title: 'Payment received',
    loadComponent: () => import('@pages/checkout-success').then((m) => m.CheckoutSuccessPage),
  },
  { path: 'checkout/cancel', redirectTo: 'cart' },
  {
    path: 'orders',
    canMatch: [authGuard],
    title: 'Orders',
    loadComponent: () => import('@pages/orders').then((m) => m.OrdersPage),
  },
  {
    path: 'my-learning',
    canMatch: [authGuard],
    title: 'My learning',
    loadComponent: () => import('@pages/my-learning').then((m) => m.MyLearningPage),
  },
  {
    path: 'learn/:courseId',
    canMatch: [authGuard],
    title: 'Learn',
    loadComponent: () => import('@pages/learn').then((m) => m.LearnPage),
  },
  {
    path: 'live/:courseId',
    canMatch: [authGuard],
    title: 'Live session',
    loadComponent: () => import('@pages/live').then((m) => m.LivePage),
  },
  {
    path: 'certificates',
    canMatch: [authGuard],
    title: 'Certificates',
    loadComponent: () => import('@pages/certificates').then((m) => m.CertificatesPage),
  },
  {
    path: 'profile',
    canMatch: [authGuard],
    title: 'Profile',
    loadComponent: () => import('@pages/profile').then((m) => m.ProfilePage),
  },
  {
    path: 'author/dashboard',
    canMatch: [authGuard],
    title: 'Dashboard',
    loadComponent: () => import('@pages/dashboard').then((m) => m.DashboardPage),
  },
  {
    path: 'author/courses/new',
    canMatch: [authGuard],
    title: 'New course',
    loadComponent: () => import('@pages/create-course').then((m) => m.CreateCoursePage),
  },
  {
    path: 'author/courses/:courseId',
    canMatch: [authGuard],
    title: 'Manage course',
    loadComponent: () => import('@pages/course-manager').then((m) => m.CourseManagerPage),
  },
  {
    path: 'author/courses/:courseId/live',
    canMatch: [authGuard],
    title: 'Host a live session',
    loadComponent: () => import('@pages/host-live').then((m) => m.HostLivePage),
  },
  {
    path: 'author/tasks',
    canMatch: [authGuard],
    title: 'Tasks',
    loadComponent: () => import('@pages/tasks').then((m) => m.TasksPage),
  },
  {
    path: 'author/tasks/quizzes/new',
    canMatch: [authGuard],
    title: 'New quiz',
    loadComponent: () => import('@pages/edit-quiz').then((m) => m.EditQuizPage),
  },
  {
    path: 'author/tasks/quizzes/:quizId',
    canMatch: [authGuard],
    title: 'Edit quiz',
    loadComponent: () => import('@pages/edit-quiz').then((m) => m.EditQuizPage),
  },
  {
    path: 'author/tasks/homework/new',
    canMatch: [authGuard],
    title: 'New homework',
    loadComponent: () => import('@pages/edit-homework').then((m) => m.EditHomeworkPage),
  },
  {
    path: 'author/tasks/homework/:homeworkId',
    canMatch: [authGuard],
    title: 'Edit homework',
    loadComponent: () => import('@pages/edit-homework').then((m) => m.EditHomeworkPage),
  },
  {
    path: 'author/tasks/homework/:homeworkId/submissions',
    canMatch: [authGuard],
    title: 'Homework submissions',
    loadComponent: () => import('@pages/homework-review').then((m) => m.HomeworkReviewPage),
  },
  // Stripe payout onboarding redirects here (Payment's Stripe:PayoutOnboardingReturnUrl / RefreshUrl).
  {
    path: 'payouts/return',
    canMatch: [authGuard],
    title: 'Payout setup',
    loadComponent: () => import('@pages/payout-return').then((m) => m.PayoutReturnPage),
  },
  {
    path: 'payouts/refresh',
    canMatch: [authGuard],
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
