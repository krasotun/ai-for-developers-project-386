import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Textarea } from 'primeng/textarea';
import {
  ApiError,
  MeetingType,
  MeetingTypesService,
} from '../../../meeting-types/meeting-types.service';

const emptyMeetingType = (): MeetingType => ({
  id: '',
  name: '',
  description: '',
  durationMinutes: 30,
});

@Component({
  selector: 'app-meeting-type-form',
  imports: [ButtonDirective, FormField, InputText, Textarea, TranslatePipe],
  templateUrl: './meeting-type-form.html',
  styleUrl: './meeting-type-form.scss',
})
export class MeetingTypeForm {
  private readonly meetingTypes = inject(MeetingTypesService);

  protected readonly meetingType = signal<MeetingType>(emptyMeetingType());
  protected readonly meetingTypeForm = form(this.meetingType, (path) => {
    required(path.id);
    required(path.name);
    required(path.description);
    required(path.durationMinutes);
    min(path.durationMinutes, 1);
  });

  protected readonly saving = signal(false);
  protected readonly saved = signal<MeetingType | null>(null);
  protected readonly error = signal<string | null>(null);

  protected async save(event: SubmitEvent): Promise<void> {
    event.preventDefault();
    if (this.saving() || this.meetingTypeForm().invalid()) {
      return;
    }

    this.saving.set(true);
    this.saved.set(null);
    this.error.set(null);
    try {
      const created = await this.meetingTypes.create(this.meetingType());
      this.saved.set(created);
      this.meetingType.set(emptyMeetingType());
    } catch (response) {
      this.error.set(errorKey(response));
    } finally {
      this.saving.set(false);
    }
  }
}

function errorKey(response: unknown): string {
  if (response instanceof HttpErrorResponse) {
    switch ((response.error as ApiError | null)?.code) {
      case 'meeting_type_exists':
        return 'admin.duplicate';
      case 'invalid_data':
        return 'admin.invalid';
    }
  }
  return 'admin.failed';
}
