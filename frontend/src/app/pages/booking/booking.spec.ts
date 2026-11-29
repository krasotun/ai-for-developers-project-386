import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Booking } from './booking';
import { provideTestTranslations, seedRussianTranslations } from '../../../testing/i18n-testing';

describe('Guest calendar', () => {
  it('shows meeting details and lets the guest select a Moscow date and slot', async () => {
    TestBed.configureTestingModule({
      imports: [Booking],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideTestTranslations()],
    });
    const fixture = TestBed.createComponent(Booking);
    seedRussianTranslations();
    fixture.detectChanges();
    const page: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne('/api/meeting-types')
      .flush([
        { id: 'consult', name: 'Консультация', description: 'Обсудим вопрос', durationMinutes: 45 },
      ]);
    await fixture.whenStable();
    expect(page.textContent).toMatch(/Консультация.*Обсудим вопрос.*45/s);
    page.querySelector('button')!.click();
    fixture.detectChanges();
    http.expectOne('/api/meeting-types/consult/slots').flush({
      fromDate: '2027-06-03',
      throughDate: '2027-06-16',
      timeZone: 'Europe/Moscow',
      slots: [{ startsAt: '2027-06-04T10:00:00+03:00', endsAt: '2027-06-04T10:45:00+03:00' }],
    });
    await fixture.whenStable();
    expect(page.textContent).toContain('Europe/Moscow');
    const date = page.querySelector('select')!;
    date.value = '2027-06-04';
    date.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    const slot = [...page.querySelectorAll('button')].find((b) => b.textContent.includes('10:00'))!;
    expect(slot.textContent).toContain('10:45');
    slot.click();
    fixture.detectChanges();
    expect(slot.getAttribute('aria-pressed')).toBe('true');
    http.verify();
  });
});
