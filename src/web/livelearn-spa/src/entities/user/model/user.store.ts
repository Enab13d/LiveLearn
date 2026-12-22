import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { firstValueFrom } from 'rxjs';
import { UserApi } from '../api/user.api';
import { User } from './user';

interface UserState {
  user: User | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

// The signed-in user's profile; global, as the header and pages share it.
export const UserStore = signalStore(
  { providedIn: 'root' },
  withState<UserState>({ user: null, status: 'idle' }),
  withMethods((store, api = inject(UserApi)) => ({
    /** Syncs the user into Identity (first sign-in creates it), then loads the profile. */
    async load(): Promise<void> {
      patchState(store, { status: 'loading' });
      try {
        await firstValueFrom(api.sync());
        patchState(store, { user: await firstValueFrom(api.getProfile()), status: 'loaded' });
      } catch (error) {
        console.error('Loading the user profile failed', error);
        patchState(store, { user: null, status: 'error' });
      }
    },
    /** The picture the user just uploaded, so the header and the profile page show it at once. */
    setAvatarUrl(avatarUrl: string): void {
      const user = store.user();
      if (user) patchState(store, { user: { ...user, avatarUrl } });
    },
    clear(): void {
      patchState(store, { user: null, status: 'idle' });
    },
  })),
);
