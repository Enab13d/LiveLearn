import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { CartStore } from '@entities/cart';
import { catchError, EMPTY, exhaustMap, pipe, tap } from 'rxjs';
import { RemoveFromCartApi } from '../api/remove-from-cart.api';

interface RemoveFromCartState {
  // the course of the last removal, for the error message
  removeCourseId: string | null;
  removeStatus: 'idle' | 'loading' | 'loaded' | 'error';
}

// Removes one course from the cart, then reloads the cart. One removal at a time: the buttons are
// disabled meanwhile. Provide it at the page.
export const RemoveFromCartStore = signalStore(
  withState<RemoveFromCartState>({ removeCourseId: null, removeStatus: 'idle' }),
  withMethods((store, api = inject(RemoveFromCartApi), cart = inject(CartStore)) => ({
    remove: rxMethod<string>(
      pipe(
        exhaustMap((courseId) => {
          patchState(store, { removeCourseId: courseId, removeStatus: 'loading' });
          return api.remove(courseId).pipe(
            tap(() => {
              patchState(store, { removeStatus: 'loaded' });
              cart.load();
            }),
            catchError((error: unknown) => {
              console.error('Removing the course from the cart failed', error);
              patchState(store, { removeStatus: 'error' });
              return EMPTY;
            }),
          );
        }),
      ),
    ),

    // forgets the last removal, so a later cart reload doesn't report it again
    reset(): void {
      patchState(store, { removeCourseId: null, removeStatus: 'idle' });
    },
  })),
);
