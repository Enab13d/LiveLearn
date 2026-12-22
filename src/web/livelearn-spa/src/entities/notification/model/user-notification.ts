// One of the signed-in user's notifications (not `Notification`: that's the DOM's). Its type (a name,
// from REST and the hub alike) is left out until something reads it.
export interface UserNotification {
  id: string;
  title: string;
  body: string;
  // an SPA route, e.g. /certificates; null when there's nowhere to go
  actionUrl: string | null;
  isRead: boolean;
  createdAt: string;
}
