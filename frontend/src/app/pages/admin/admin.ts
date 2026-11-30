import { Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { MeetingTypeForm } from './meeting-type-form/meeting-type-form';

@Component({
  selector: 'app-admin',
  imports: [MeetingTypeForm, TranslatePipe],
  templateUrl: './admin.html',
  styleUrl: './admin.scss',
})
export class Admin {}
