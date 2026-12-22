// Catalog's LiveTicketDto and Streaming's live-session DTOs.
export interface LiveTicketDto {
  ticket: string;
  courseId: string;
  expiresAt: string;
}

// playbackUrl carries no credential: hls.js sends the watch ticket as a bearer token.
export interface ActiveLiveSessionDto {
  sessionId: string;
  courseId: string;
  hostId: string;
  title: string;
  startedAt: string;
  playbackUrl: string;
}
