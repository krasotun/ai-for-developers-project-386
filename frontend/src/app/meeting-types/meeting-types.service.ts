import { Service, inject } from '@angular/core';
import type { Observable } from 'rxjs';
import { Api } from '../api/api';
import { createMeetingType } from '../api/functions';
import type { InvalidDataError, MeetingType, MeetingTypeExistsError } from '../api/models';

export type { MeetingType };

/** Error body of a rejected request; `code` is the stable reason clients switch on. */
export type ApiError = InvalidDataError | MeetingTypeExistsError;

@Service()
export class MeetingTypesService {
  private readonly api = inject(Api);

  create(meetingType: MeetingType): Observable<MeetingType> {
    return this.api.invoke(createMeetingType, { body: meetingType });
  }
}
