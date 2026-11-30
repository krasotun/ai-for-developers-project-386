import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonDirective } from 'primeng/button';
import type { Slot } from '../../api/models';
import { MeetingTypesService } from '../../meeting-types/meeting-types.service';
import { calendarDates, slotsOnDate } from './calendar-dates';

@Component({
  selector: 'app-booking',
  imports: [ButtonDirective, TranslatePipe],
  templateUrl: './booking.html',
  styleUrl: './booking.scss',
})
export class Booking {
  private readonly meetingTypes = inject(MeetingTypesService);

  protected readonly catalog = rxResource({ stream: () => this.meetingTypes.list() });
  protected readonly meetingTypeId = signal<string | undefined>(undefined);
  protected readonly window = rxResource({
    params: this.meetingTypeId,
    stream: ({ params: id }) => this.meetingTypes.slots(id),
  });
  protected readonly dates = computed(() => {
    const window = this.window.hasValue() ? this.window.value() : undefined;
    return window ? calendarDates(window.fromDate, window.throughDate) : [];
  });
  protected readonly date = linkedSignal(() => this.dates()[0]);
  protected readonly slots = computed(() => {
    const window = this.window.hasValue() ? this.window.value() : undefined;
    return slotsOnDate(window?.slots ?? [], this.date());
  });
  protected readonly startsAt = linkedSignal<Slot[], string | undefined>({
    source: this.slots,
    computation: () => undefined,
  });

  protected selectDate(event: Event): void {
    if (event.target instanceof HTMLSelectElement) {
      this.date.set(event.target.value);
    }
  }
}
