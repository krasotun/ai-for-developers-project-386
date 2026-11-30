import { Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { BookingsService } from '../../../bookings/bookings.service';

@Component({
  selector: 'app-upcoming-bookings',
  imports: [TranslatePipe],
  templateUrl: './upcoming-bookings.html',
})
export class UpcomingBookings {
  private readonly bookings = inject(BookingsService);

  protected readonly upcoming = rxResource({ stream: () => this.bookings.listUpcoming() });
}
