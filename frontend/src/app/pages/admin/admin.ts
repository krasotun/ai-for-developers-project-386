import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { TranslatePipe } from '@ngx-translate/core';

interface MeetingType {
  id: string;
  name: string;
  description: string;
  durationMinutes: number;
}

@Component({
  selector: 'app-admin',
  imports: [TranslatePipe],
  templateUrl: './admin.html',
})
export class Admin {
  private readonly http = inject(HttpClient);
  protected readonly error = signal('');
  protected readonly saving = signal(false);
  protected readonly saved = signal<MeetingType | null>(null);

  protected create(event: SubmitEvent, form: HTMLFormElement) {
    event.preventDefault();
    if (this.saving()) return;
    this.saving.set(true);
    this.saved.set(null);
    this.error.set('');
    const fields = new FormData(form);
    this.http
      .post<MeetingType>('/api/meeting-types', {
        id: fields.get('id'),
        name: fields.get('name'),
        description: fields.get('description'),
        durationMinutes: Number(fields.get('durationMinutes')),
      })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (result) => this.saved.set(result),
        error: (response: HttpErrorResponse) => {
          switch (response.error?.code) {
            case 'meeting_type_exists':
              this.error.set('admin.duplicate');
              break;
            case 'invalid_data':
              this.error.set('admin.invalid');
              break;
            default:
              this.error.set('admin.failed');
          }
        },
      });
  }
}
