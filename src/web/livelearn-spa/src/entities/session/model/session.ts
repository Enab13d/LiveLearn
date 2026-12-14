export interface Session {
  userId: string;
  accessToken: string;
  idToken: string;
  refreshToken?: string;
  /** Epoch milliseconds when the access token expires. */
  expiresAt: number;
}
