import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Admin } from './admin';
import { provideTestTranslations, seedRussianTranslations } from '../../../testing/i18n-testing';

describe('Admin meeting type form', () => {
  async function submit() {
    TestBed.configureTestingModule({
      imports: [Admin],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideTestTranslations()],
    });
    const fixture = TestBed.createComponent(Admin);
    seedRussianTranslations();
    await fixture.whenStable();
    const page: HTMLElement = fixture.nativeElement;
    const form = page.querySelector('form')!;
    const data = {
      id: 'consult',
      name: 'Консультация',
      description: 'Обсудим вопрос',
      durationMinutes: 45,
    };
    for (const [name, value] of Object.entries(data)) {
      const input = form.elements.namedItem(name) as HTMLInputElement;
      input.value = String(value);
      input.dispatchEvent(new Event('input', { bubbles: true }));
    }
    form.querySelector('button')!.click();
    const request = TestBed.inject(HttpTestingController).expectOne('/api/meeting-types');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(data);
    return { request, fixture, page, data };
  }

  it('shows the saved name and duration', async () => {
    const { request, fixture, page, data } = await submit();
    request.flush(data, { status: 201, statusText: 'Created' });
    await fixture.whenStable();
    expect(page.querySelector('[role="status"]')?.textContent).toMatch(/Консультация.*45/s);
  });
  it('explains why the server rejected the identifier', async () => {
    const { request, fixture, page } = await submit();
    request.flush(
      { code: 'meeting_type_exists', message: 'Identifier in use' },
      { status: 409, statusText: 'Conflict' },
    );
    await fixture.whenStable();
    expect(page.querySelector('[role="alert"]')?.textContent).toContain(
      'Этот идентификатор уже занят',
    );
  });
});
