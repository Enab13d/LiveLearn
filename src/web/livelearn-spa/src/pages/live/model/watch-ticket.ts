// A Catalog watch ticket for the course's live session; MediaMTX checks it when the player starts.
export interface WatchTicket {
  ticket: string;
  expiresAt: Date;
}
