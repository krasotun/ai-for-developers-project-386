import { TestBed } from '@angular/core/testing';
import { Booking } from './booking';
import {
  provideTestTranslations,
  RU,
  seedRussianTranslations,
} from '../../../testing/i18n-testing';

describe('Booking (smoke)', () => {
  it('renders the placeholder text', async () => {
    await TestBed.configureTestingModule({
      imports: [Booking],
      providers: [provideTestTranslations()],
    }).compileComponents();

    const fixture = TestBed.createComponent(Booking);
    seedRussianTranslations();
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain(RU.booking.title);
    expect(compiled.querySelector('p')?.textContent).toContain(RU.booking.stub);
  });
});
