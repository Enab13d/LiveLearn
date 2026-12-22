export interface LiveSession {
  id: string;
  courseId: string;
  hostId: string;
  title: string;
  startedAt: Date;
  playbackUrl: string;
}

// What the host pastes into OBS; Streaming's DTO as is. streamKey is "{sessionId}?token={secret}" and
// is returned only once, when the session starts.
export interface StartedLiveSession {
  sessionId: string;
  serverUrl: string;
  streamKey: string;
}
