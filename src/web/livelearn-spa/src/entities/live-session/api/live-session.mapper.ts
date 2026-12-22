import { LiveSession } from '../model/live-session';
import { ActiveLiveSessionDto } from './live-session.dto';

export function toLiveSession(dto: ActiveLiveSessionDto): LiveSession {
  return {
    id: dto.sessionId,
    courseId: dto.courseId,
    hostId: dto.hostId,
    title: dto.title,
    startedAt: new Date(dto.startedAt),
    playbackUrl: dto.playbackUrl,
  };
}
