import { TestBed } from '@angular/core/testing';
import { Admin } from './admin';
import {
  provideTestTranslations,
  RU,
  seedRussianTranslations,
} from '../../../testing/i18n-testing';

describe('Admin (smoke)', () => {
  it('renders the placeholder text', async () => {
    await TestBed.configureTestingModule({
      imports: [Admin],
      providers: [provideTestTranslations()],
    }).compileComponents();

    const fixture = TestBed.createComponent(Admin);
    seedRussianTranslations();
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain(RU.admin.title);
    expect(compiled.querySelector('p')?.textContent).toContain(RU.admin.stub);
  });
});
