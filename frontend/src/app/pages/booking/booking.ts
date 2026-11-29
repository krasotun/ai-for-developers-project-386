import { httpResource } from '@angular/common/http';
import { Component, computed, linkedSignal, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { MeetingType } from '../../meeting-type';

interface Slot {
  startsAt: string;
  endsAt: string;
}

interface SlotWindow {
  timeZone: string;
  fromDate: string;
  throughDate: string;
  slots: Slot[];
}

@Component({
  selector: 'app-booking',
  imports: [TranslatePipe],
  templateUrl: './booking.html',
})
export class Booking {
  protected readonly types = httpResource<MeetingType[]>(() => '/api/meeting-types');
  protected readonly typeId = signal<string | null>(null);
  protected readonly calendar = httpResource<SlotWindow>(() => {
    const id = this.typeId();
    return id === null ? undefined : `/api/meeting-types/${encodeURIComponent(id)}/slots`;
  });

  protected readonly dates = computed(() => {
    const dates: string[] = [];
    if (this.calendar.hasValue()) {
      const { fromDate, throughDate } = this.calendar.value();
      const day = new Date(`${fromDate}T00:00:00Z`);
      while (day.toISOString().slice(0, 10) <= throughDate) {
        dates.push(day.toISOString().slice(0, 10));
        day.setUTCDate(day.getUTCDate() + 1);
      }
    }
    return dates;
  });
  protected readonly date = linkedSignal(() => this.dates()[0] ?? '');
  protected readonly slots = computed(() =>
    this.calendar.hasValue()
      ? this.calendar.value().slots.filter((slot) => slot.startsAt.startsWith(this.date()))
      : [],
  );
  protected readonly selected = linkedSignal<Slot[], Slot | null>({
    source: this.slots,
    computation: () => null,
  });
}
