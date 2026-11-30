import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Booking } from './booking';
import '../../../testing/setup';
import {
  provideTestTranslations,
  RU,
  seedRussianTranslations,
} from '../../../testing/i18n-testing';

describe('Booking', () => {
  it('lets the guest choose a meeting type, a Moscow date and a time slot', async () => {
    await TestBed.configureTestingModule({
      imports: [Booking],
      providers: [provideTestTranslations(), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    const fixture = TestBed.createComponent(Booking);
    seedRussianTranslations();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/meeting-types').flush([
      {
        id: 'consult',
        name: 'Консультация',
        description: 'Обсуждение вопроса',
        durationMinutes: 45,
      },
    ]);
    await fixture.whenStable();

    expect(compiled.querySelector('h1')?.textContent).toContain(RU.booking.title);
    expect(compiled.textContent).toContain('Обсуждение вопроса');
    expect(compiled.textContent).toContain('45');
    compiled.querySelector<HTMLButtonElement>('button')?.click();
    fixture.detectChanges();
    http.expectOne('/api/meeting-types/consult/slots').flush({
      timeZone: 'Europe/Moscow',
      fromDate: '2027-06-03',
      throughDate: '2027-06-16',
      slots: [{ startsAt: '2027-06-04T10:00:00+03:00', endsAt: '2027-06-04T10:45:00+03:00' }],
    });
    await fixture.whenStable();

    expect(compiled.textContent).toContain('Europe/Moscow');
    const dates = compiled.querySelector<HTMLSelectElement>('select')!;
    expect(dates.options).toHaveLength(14);
    dates.value = '2027-06-04';
    dates.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    const slot = Array.from(compiled.querySelectorAll('button')).find((button) =>
      button.textContent.includes('10:00'),
    );
    expect(slot?.textContent).toContain('10:45');
    slot?.click();
    await fixture.whenStable();

    expect(slot?.getAttribute('aria-pressed')).toBe('true');
    http.verify();
  });
});
