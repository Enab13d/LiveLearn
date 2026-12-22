import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { map, Observable } from 'rxjs';
import { Certificate } from '../model/certificate';
import { CertificateDownloadUrlDto } from './certificate.dto';

@Service()
export class CertificateApi {
  private readonly http = inject(HttpClient);
  private readonly certificatesUrl = `${inject(ENVIRONMENT).gatewayUrl}/certificate/api/certificates`;

  /** The signed-in student's certificates, newest first. */
  getMine(): Observable<Certificate[]> {
    return this.http.get<Certificate[]>(`${this.certificatesUrl}/my`);
  }

  /** A fresh presigned link to the PDF; 404 for someone else's certificate. */
  getDownloadUrl(id: string): Observable<string> {
    return this.http
      .get<CertificateDownloadUrlDto>(`${this.certificatesUrl}/${id}/download-url`)
      .pipe(map(({ downloadUrl }) => downloadUrl));
  }
}
