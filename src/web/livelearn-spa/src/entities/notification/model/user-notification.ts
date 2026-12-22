// One of the signed-in user's notifications (not `Notification`: that's the DOM's). Its type isn't
// read yet: REST sends it as a name, the hub as a number.
export interface UserNotification {
  id: string;
  title: string;
  body: string;
  // an SPA route, e.g. /certificates; null when there's nowhere to go
  actionUrl: string | null;
  isRead: boolean;
  createdAt: string;
}
