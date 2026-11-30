import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** Meeting type offered by the owner, as described in the API contract. */
export interface MeetingType {
  id: string;
  name: string;
  description: string;
  durationMinutes: number;
}

/** Error body of a rejected request; `code` is the stable reason clients switch on. */
export interface ApiError {
  code: string;
  message: string;
}

@Service()
export class MeetingTypesService {
  private readonly http = inject(HttpClient);

  create(meetingType: MeetingType): Promise<MeetingType> {
    return firstValueFrom(this.http.post<MeetingType>('/api/meeting-types', meetingType));
  }
}
