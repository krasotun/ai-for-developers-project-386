import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Booking } from './booking';
import { provideTestTranslations, seedRussianTranslations } from '../../../testing/i18n-testing';

describe('Guest calendar', () => {
  async function selectSlot() {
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
    return { page, fixture, http };
  }

  it('confirms the selected Moscow slot without contact details', async () => {
    const { page, fixture, http } = await selectSlot();
    expect(page.querySelector('input')).toBeNull();
    const confirm = [...page.querySelectorAll('button')].find((b) =>
      b.textContent.includes('Подтвердить'),
    )!;
    confirm.click();
    const request = http.expectOne({ method: 'POST', url: '/api/bookings' });
    expect(request.request.body).toEqual({
      meetingTypeId: 'consult',
      startsAt: '2027-06-04T10:00:00+03:00',
    });
    request.flush({
      id: 'b-17',
      meetingTypeId: 'consult',
      meetingTypeName: 'Консультация',
      startsAt: '2027-06-04T10:00:00+03:00',
      endsAt: '2027-06-04T10:45:00+03:00',
    });
    fixture.detectChanges();
    expect(page.querySelector('[role="status"]')?.textContent).toMatch(
      /Запись подтверждена.*Консультация.*2027-06-04.*10:00.*10:45/s,
    );
    http.expectOne('/api/meeting-types/consult/slots').flush({
      fromDate: '2027-06-03',
      throughDate: '2027-06-16',
      timeZone: 'Europe/Moscow',
      slots: [],
    });
    http.verify();
  });

  it.each([
    ['slot_taken', 409, 'Это время уже занято. Выберите другой слот'],
    ['invalid_start', 400, 'Это время уже недоступно. Выберите другой слот'],
  ] as const)('offers another slot after %s', async (code, status, message) => {
    const { page, fixture, http } = await selectSlot();
    const button = (text: string) =>
      [...page.querySelectorAll('button')].find((b) => b.textContent.includes(text));
    button('Подтвердить')!.click();
    http.expectOne('/api/bookings').flush({ code, message }, { status, statusText: 'Rejected' });
    fixture.detectChanges();
    expect(page.querySelector('[role="alert"]')?.textContent).toContain(message);
    http.expectOne('/api/meeting-types/consult/slots').flush({
      fromDate: '2027-06-03',
      throughDate: '2027-06-16',
      timeZone: 'Europe/Moscow',
      slots: [{ startsAt: '2027-06-04T11:00:00+03:00', endsAt: '2027-06-04T11:45:00+03:00' }],
    });
    await fixture.whenStable();
    expect(button('10:00')).toBeUndefined();
    button('11:00')!.click();
    fixture.detectChanges();
    expect(page.querySelector('[role="status"]')?.textContent).toContain('11:00');
    expect(button('Подтвердить')?.disabled).toBe(false);
    http.verify();
  });
});
