import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { CartStore } from '@entities/cart';
import { catchError, EMPTY, exhaustMap, pipe, tap } from 'rxjs';
import { AddToCartApi } from '../api/add-to-cart.api';

// Ordering's refusals the button explains; anything else is 'failed'
export type AddToCartError =
  'CartFull' | 'Unpublished' | 'OwnCourse' | 'AlreadyEnrolled' | 'PendingOrder' | 'failed';

const refusals: readonly string[] = [
  'CartFull',
  'Unpublished',
  'OwnCourse',
  'AlreadyEnrolled',
  'PendingOrder',
] satisfies readonly AddToCartError[];

function isRefusal(code: string | undefined): code is Exclude<AddToCartError, 'failed'> {
  return code !== undefined && refusals.includes(code);
}

interface AddToCartState {
  // the course of the last add: the page is reused when a link leads to another course
  addCourseId: string | null;
  addStatus: 'idle' | 'loading' | 'loaded' | 'error';
  addError: AddToCartError | null;
}

// Adds one course to the cart, then reloads the cart so its count and prices come from Ordering.
// Provide it at the page.
export const AddToCartStore = signalStore(
  withState<AddToCartState>({ addCourseId: null, addStatus: 'idle', addError: null }),
  withMethods((store, api = inject(AddToCartApi), cart = inject(CartStore)) => ({
    add: rxMethod<string>(
      pipe(
        exhaustMap((courseId) => {
          patchState(store, { addCourseId: courseId, addStatus: 'loading', addError: null });
          return api.add(courseId).pipe(
            tap(() => {
              patchState(store, { addStatus: 'loaded' });
              cart.load();
            }),
            catchError((error: unknown) => {
              const code = errorCode(error);
              // added in another tab: the goal is met, so it counts as done
              if (code === 'AlreadyInCart') {
                patchState(store, { addStatus: 'loaded' });
                cart.load();
                return EMPTY;
              }
              const addError = isRefusal(code) ? code : 'failed';
              if (addError === 'failed')
                console.error('Adding the course to the cart failed', error);
              patchState(store, { addStatus: 'error', addError });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
  })),
);

// 'CartErrors.CartFull' → 'CartFull'
function errorCode(error: unknown): string | undefined {
  if (!(error instanceof HttpErrorResponse)) return undefined;
  const title = (error.error as { title?: string } | null)?.title;
  return title?.startsWith('CartErrors.') ? title.slice('CartErrors.'.length) : undefined;
}
