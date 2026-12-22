import { UserNotification } from '../model/user-notification';

// Notification's page of notifications: the notifications themselves already match the model.
// unreadCount covers all of them, not only this page.
export interface UserNotificationsDto {
  notifications: {
    items: UserNotification[];
    currentPage: number;
    pageSize: number;
    totalCount: number;
  };
  unreadCount: number;
}
