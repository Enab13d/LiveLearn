import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { map, Observable } from 'rxjs';
import { User } from '../model/user';

// Identity's UserProfileDto; it sends empty strings for fields the user hasn't filled in.
interface UserProfileDto {
  id: string;
  email: string;
  displayName: string;
  avatarUrl: string;
  bio: string;
}

@Service()
export class UserApi {
  private readonly http = inject(HttpClient);

  /** Creates or updates the Identity user from the access token's claims. */
  sync(): Observable<void> {
    // no body: Identity reads the user from the access token
    return this.http.post<void>('/identity/api/users/sync', null);
  }

  getProfile(): Observable<User> {
    return this.http.get<UserProfileDto>('/identity/api/users/profile').pipe(
      map((dto) => ({
        id: dto.id,
        email: dto.email,
        displayName: dto.displayName,
        avatarUrl: dto.avatarUrl || null,
        bio: dto.bio,
      })),
    );
  }
}
