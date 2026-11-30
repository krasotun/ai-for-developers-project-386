import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Admin } from './admin';
import {
  provideTestTranslations,
  RU,
  seedRussianTranslations,
} from '../../../testing/i18n-testing';

interface MeetingType {
  id: string;
  name: string;
  description: string;
  durationMinutes: number;
}

const meetingType: MeetingType = {
  id: 'consult',
  name: 'Консультация',
  description: 'Обсудим вопрос',
  durationMinutes: 45,
};

async function renderAdmin(): Promise<{
  fixture: ComponentFixture<Admin>;
  page: HTMLElement;
  http: HttpTestingController;
}> {
  await TestBed.configureTestingModule({
    imports: [Admin],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideTestTranslations()],
  }).compileComponents();

  const fixture = TestBed.createComponent(Admin);
  seedRussianTranslations();
  fixture.detectChanges();
  await fixture.whenStable();
  return {
    fixture,
    page: fixture.nativeElement as HTMLElement,
    http: TestBed.inject(HttpTestingController),
  };
}

function fillMeetingTypeForm(page: HTMLElement): void {
  const values: Record<string, string> = {
    'meeting-type-id': meetingType.id,
    'meeting-type-name': meetingType.name,
    'meeting-type-description': meetingType.description,
    'meeting-type-duration': String(meetingType.durationMinutes),
  };
  for (const [id, value] of Object.entries(values)) {
    const input = page.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event('input', { bubbles: true }));
  }
}

function submitMeetingTypeForm(page: HTMLElement): void {
  page
    .querySelector('form')!
    .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
}

describe('Admin page', () => {
  it('creates a meeting type and shows its name and duration', async () => {
    const { fixture, page, http } = await renderAdmin();
    expect(page.textContent).toContain(RU.admin.profile);

    fillMeetingTypeForm(page);
    submitMeetingTypeForm(page);

    const request = http.expectOne('/api/meeting-types');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(meetingType);
    request.flush(meetingType, { status: 201, statusText: 'Created' });

    await fixture.whenStable();
    fixture.detectChanges();

    const status = page.querySelector('[role="status"]');
    expect(status?.textContent).toContain(meetingType.name);
    expect(status?.textContent).toContain(String(meetingType.durationMinutes));
  });

  it('does not send an incomplete meeting type', async () => {
    const { page, http } = await renderAdmin();

    submitMeetingTypeForm(page);

    http.expectNone('/api/meeting-types');
  });

  it('explains why the identifier was rejected', async () => {
    const { fixture, page, http } = await renderAdmin();
    fillMeetingTypeForm(page);
    submitMeetingTypeForm(page);

    http
      .expectOne('/api/meeting-types')
      .flush(
        { code: 'meeting_type_exists', message: 'Identifier in use' },
        { status: 409, statusText: 'Conflict' },
      );

    await fixture.whenStable();
    fixture.detectChanges();

    expect(page.querySelector('[role="alert"]')?.textContent).toContain(RU.admin.duplicate);
    expect(page.querySelector('[role="status"]')).toBeNull();
  });

  it('explains why the data was rejected', async () => {
    const { fixture, page, http } = await renderAdmin();
    fillMeetingTypeForm(page);
    submitMeetingTypeForm(page);

    http
      .expectOne('/api/meeting-types')
      .flush(
        { code: 'invalid_data', message: 'Duration must be a positive whole number' },
        { status: 400, statusText: 'Bad Request' },
      );

    await fixture.whenStable();
    fixture.detectChanges();

    expect(page.querySelector('[role="alert"]')?.textContent).toContain(RU.admin.invalid);
  });
});
