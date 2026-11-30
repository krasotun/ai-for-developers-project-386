import { Service, inject } from '@angular/core';
import type { Observable } from 'rxjs';
import { Api } from '../api/api';
import { createMeetingType, listMeetingTypes, listSlots } from '../api/functions';
import type {
  InvalidDataError,
  MeetingType,
  MeetingTypeExistsError,
  SlotWindow,
} from '../api/models';

export type { MeetingType };

/** Error body of a rejected request; `code` is the stable reason clients switch on. */
export type ApiError = InvalidDataError | MeetingTypeExistsError;

@Service()
export class MeetingTypesService {
  private readonly api = inject(Api);

  list(): Observable<MeetingType[]> {
    return this.api.invoke(listMeetingTypes);
  }

  slots(id: string): Observable<SlotWindow> {
    return this.api.invoke(listSlots, { id });
  }

  create(meetingType: MeetingType): Observable<MeetingType> {
    return this.api.invoke(createMeetingType, { body: meetingType });
  }
}
