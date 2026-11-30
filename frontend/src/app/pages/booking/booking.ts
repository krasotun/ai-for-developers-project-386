import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonDirective } from 'primeng/button';
import { finalize } from 'rxjs';
import type {
  Booking as BookingResult,
  InvalidStartError,
  Slot,
  SlotTakenError,
} from '../../api/models';
import { BookingsService } from '../../bookings/bookings.service';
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
  private readonly bookings = inject(BookingsService);
  private readonly destroyRef = inject(DestroyRef);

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
  protected readonly date = linkedSignal<string[], string | undefined>({
    source: this.dates,
    computation: (dates, previous) => {
      const selected = previous?.value;
      return selected && dates.includes(selected) ? selected : dates[0];
    },
  });
  protected readonly slots = computed(() => {
    const window = this.window.hasValue() ? this.window.value() : undefined;
    return slotsOnDate(window?.slots ?? [], this.date());
  });
  protected readonly startsAt = linkedSignal<Slot[], string | undefined>({
    source: this.slots,
    computation: () => undefined,
  });

  protected readonly saving = signal(false);
  protected readonly confirmed = signal<BookingResult | null>(null);
  protected readonly confirmationError = signal<string | null>(null);

  protected selectType(id: string): void {
    this.clearFeedback();
    this.meetingTypeId.set(id);
  }

  protected selectDate(event: Event): void {
    if (event.target instanceof HTMLSelectElement) {
      this.clearFeedback();
      this.date.set(event.target.value);
    }
  }

  protected selectSlot(startsAt: string): void {
    this.clearFeedback();
    this.startsAt.set(startsAt);
  }

  protected confirm(): void {
    const meetingTypeId = this.meetingTypeId();
    const startsAt = this.startsAt();
    if (this.saving() || !meetingTypeId || !startsAt) {
      return;
    }

    this.clearFeedback();
    this.saving.set(true);
    this.bookings
      .create({ meetingTypeId, startsAt })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.saving.set(false)),
      )
      .subscribe({
        next: (booking) => {
          this.confirmed.set(booking);
          this.reloadSlots();
        },
        error: (response: unknown) => {
          const message = confirmationErrorKey(response);
          this.confirmationError.set(message);
          if (message === 'booking.slotTaken' || message === 'booking.invalidStart') {
            this.reloadSlots();
          }
        },
      });
  }

  private clearFeedback(): void {
    this.confirmed.set(null);
    this.confirmationError.set(null);
  }

  private reloadSlots(): void {
    this.startsAt.set(undefined);
    this.window.reload();
  }
}

function confirmationErrorKey(response: unknown): string {
  if (response instanceof HttpErrorResponse) {
    switch ((response.error as InvalidStartError | SlotTakenError | null)?.code) {
      case 'slot_taken':
        return 'booking.slotTaken';
      case 'invalid_start':
        return 'booking.invalidStart';
    }
  }
  return 'booking.confirmationFailed';
}
