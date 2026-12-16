import { InjectionToken, Signal } from '@angular/core';

// The signed-in user's access token, undefined when signed out. Provided by the app from the session,
// which lives in a higher layer; hubs stop once it's gone.
export const HUB_ACCESS_TOKEN = new InjectionToken<Signal<string | undefined>>('HUB_ACCESS_TOKEN');
