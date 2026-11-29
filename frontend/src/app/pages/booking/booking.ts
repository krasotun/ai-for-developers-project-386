import { HttpClient, HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import { MeetingType } from '../../meeting-type';

interface Slot {
  startsAt: string;
  endsAt: string;
}

interface BookingReceipt extends Slot {
  meetingTypeName: string;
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
  private readonly http = inject(HttpClient);
  protected readonly error = signal('');
  protected readonly pending = signal(false);
  protected readonly receipt = signal<BookingReceipt | null>(null);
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
  protected readonly date = linkedSignal<string[], string>({
    source: this.dates,
    computation: (days, previous) =>
      previous && days.includes(previous.value) ? previous.value : (days[0] ?? ''),
  });
  protected readonly slots = computed(() =>
    this.calendar.hasValue()
      ? this.calendar.value().slots.filter((slot) => slot.startsAt.startsWith(this.date()))
      : [],
  );
  protected readonly selected = linkedSignal<Slot[], Slot | null>({
    source: this.slots,
    computation: () => null,
  });

  protected confirm() {
    const startsAt = this.selected()?.startsAt;
    if (!startsAt || this.pending()) return;
    this.error.set('');
    this.pending.set(true);
    this.http
      .post<BookingReceipt>('/api/bookings', { meetingTypeId: this.typeId(), startsAt })
      .pipe(finalize(() => this.pending.set(false)))
      .subscribe({
        next: (receipt) => {
          this.receipt.set(receipt);
          this.selected.set(null);
          this.calendar.reload();
        },
        error: (response: HttpErrorResponse) => {
          switch (response.error?.code) {
            case 'slot_taken':
              this.error.set('booking.taken');
              break;
            case 'invalid_start':
              this.error.set('booking.unavailable');
              break;
            default:
              this.error.set('booking.confirmFailed');
              return;
          }
          this.selected.set(null);
          this.calendar.reload();
        },
      });
  }
}
