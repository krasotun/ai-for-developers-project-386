import { Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-booking',
  imports: [TranslatePipe],
  templateUrl: './booking.html',
})
export class Booking {}
