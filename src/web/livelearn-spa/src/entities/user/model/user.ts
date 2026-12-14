export interface User {
  id: string;
  email: string;
  displayName: string;
  // null until the user uploads one
  avatarUrl: string | null;
  bio: string;
}
