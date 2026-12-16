import { computed, inject } from '@angular/core';
import { patchState, signalStore, type, withComputed, withMethods, withState } from '@ngrx/signals';
import {
  entityConfig,
  removeAllEntities,
  setAllEntities,
  withEntities,
} from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, pipe, switchMap, tap } from 'rxjs';
import { CartApi } from '../api/cart.api';
import { CartItem } from './cart';

const cartItemConfig = entityConfig({
  entity: type<CartItem>(),
  selectId: (item) => item.courseId,
});

interface CartState {
  total: number;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

// The signed-in student's cart; global, as the header shows its size. The app loads it on sign-in
// and resets it on sign-out; features reload it after changing the cart.
export const CartStore = signalStore(
  { providedIn: 'root' },
  withEntities(cartItemConfig),
  withState<CartState>({ total: 0, status: 'idle' }),
  withComputed(({ ids }) => ({
    count: computed(() => ids().length),
  })),
  withMethods((store, api = inject(CartApi)) => ({
    // keeps the items shown while reloading, so the header count doesn't flicker
    load: rxMethod<void>(
      pipe(
        tap(() => patchState(store, { status: 'loading' })),
        switchMap(() =>
          api.get().pipe(
            tap((cart) =>
              patchState(store, setAllEntities(cart.items, cartItemConfig), {
                total: cart.total,
                status: 'loaded',
              }),
            ),
            catchError((error: unknown) => {
              console.error('Loading the cart failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),

    reset(): void {
      patchState(store, removeAllEntities(), { total: 0, status: 'idle' });
    },

    has(courseId: string): boolean {
      return store.entityMap()[courseId] !== undefined;
    },
  })),
);
