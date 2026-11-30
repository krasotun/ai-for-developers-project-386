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

const firstSlot = {
  startsAt: '2027-06-04T10:00:00+03:00',
  endsAt: '2027-06-04T10:45:00+03:00',
};
const nextSlot = {
  startsAt: '2027-06-04T11:00:00+03:00',
  endsAt: '2027-06-04T11:45:00+03:00',
};
const slotWindow = {
  timeZone: 'Europe/Moscow',
  fromDate: '2027-06-03',
  throughDate: '2027-06-16',
};

describe('Booking', () => {
  it('lets the guest choose and confirm a Moscow time slot without contact details', async () => {
    const { fixture, compiled, http } = await chooseDate();
    const slot = findButton(compiled, '10:00–10:45');
    expect(slot).toBeDefined();
    slot?.click();
    await fixture.whenStable();

    expect(slot?.getAttribute('aria-pressed')).toBe('true');
    expect(compiled.querySelector('input')).toBeNull();
    findButton(compiled, RU.booking.confirm)?.click();
    const request = http.expectOne({ method: 'POST', url: '/api/bookings' });
    expect(request.request.body).toEqual({
      meetingTypeId: 'consult',
      startsAt: firstSlot.startsAt,
    });
    request.flush({
      id: 'booking-1',
      meetingTypeId: 'consult',
      meetingTypeName: 'Консультация',
      ...firstSlot,
    });
    fixture.detectChanges();
    http.expectOne('/api/meeting-types/consult/slots').flush({ ...slotWindow, slots: [] });
    await fixture.whenStable();

    expect(compiled.querySelector('[role="status"]')?.textContent).toContain('Запись подтверждена');
    expect(compiled.querySelector('[role="status"]')?.textContent).toContain('10:00–10:45');
    http.verify();
  });

  it.each([
    [409, 'slot_taken', 'Это время уже занято. Выберите другой слот'],
    [400, 'invalid_start', 'Это время недоступно. Выберите другой слот.'],
  ])('lets the guest choose another slot after error %i %s', async (status, code, message) => {
    const { fixture, compiled, http } = await chooseDate();
    findButton(compiled, '10:00–10:45')?.click();
    await fixture.whenStable();
    findButton(compiled, RU.booking.confirm)?.click();
    http
      .expectOne({ method: 'POST', url: '/api/bookings' })
      .flush({ code, message }, { status, statusText: message });
    fixture.detectChanges();
    http.expectOne('/api/meeting-types/consult/slots').flush({ ...slotWindow, slots: [nextSlot] });
    await fixture.whenStable();

    expect(compiled.querySelector('[role="alert"]')?.textContent).toContain(message);
    expect(compiled.querySelector<HTMLSelectElement>('select')?.value).toBe('2027-06-04');
    expect(findButton(compiled, '10:00–10:45')).toBeUndefined();
    findButton(compiled, '11:00–11:45')?.click();
    await fixture.whenStable();
    expect(compiled.querySelector('[role="alert"]')).toBeNull();

    findButton(compiled, RU.booking.confirm)?.click();
    const request = http.expectOne({ method: 'POST', url: '/api/bookings' });
    expect(request.request.body).toEqual({
      meetingTypeId: 'consult',
      startsAt: nextSlot.startsAt,
    });
    request.flush({
      id: 'booking-2',
      meetingTypeId: 'consult',
      meetingTypeName: 'Консультация',
      ...nextSlot,
    });
    fixture.detectChanges();
    http.expectOne('/api/meeting-types/consult/slots').flush({ ...slotWindow, slots: [] });
    await fixture.whenStable();
    http.verify();
  });
});

async function chooseDate() {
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
  findButton(compiled, RU.booking.choose)?.click();
  fixture.detectChanges();
  http
    .expectOne('/api/meeting-types/consult/slots')
    .flush({ ...slotWindow, slots: [firstSlot, nextSlot] });
  await fixture.whenStable();

  expect(compiled.textContent).toContain('Europe/Moscow');
  const dates = compiled.querySelector<HTMLSelectElement>('select')!;
  expect(dates.options).toHaveLength(14);
  dates.value = '2027-06-04';
  dates.dispatchEvent(new Event('change'));
  await fixture.whenStable();
  return { fixture, compiled, http };
}

function findButton(root: HTMLElement, text: string): HTMLButtonElement | undefined {
  return Array.from(root.querySelectorAll('button')).find(
    (button) => button.textContent.trim() === text,
  );
}
