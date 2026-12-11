import { TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { I18nService } from '../../core/i18n/i18n.service';
import { trimmedRequired } from '../../core/validation/form-validators';
import { FieldErrorComponent } from './field-error.component';

describe('FieldErrorComponent', () => {
  let i18n: I18nService;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [FieldErrorComponent]
    }).compileComponents();
    i18n = TestBed.inject(I18nService);
    i18n.setLanguage('en');
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('does not render when control is untouched and clean', () => {
    const ctrl = new FormControl('', [trimmedRequired]);
    const fixture = TestBed.createComponent(FieldErrorComponent);
    fixture.componentRef.setInput('control', ctrl);
    fixture.detectChanges();

    const p = (fixture.nativeElement as HTMLElement).querySelector('p');
    expect(p).toBeNull();
  });

  it('renders error message with expected styling when invalid and touched or dirty', () => {
    const ctrl = new FormControl('', [trimmedRequired]);
    ctrl.markAsTouched();

    const fixture = TestBed.createComponent(FieldErrorComponent);
    fixture.componentRef.setInput('control', ctrl);
    fixture.detectChanges();

    const p = (fixture.nativeElement as HTMLElement).querySelector('p');
    expect(p).not.toBeNull();
    expect(p?.className).toContain('text-xs');
    expect(p?.className).toContain('text-[#991B1B]');
    expect(p?.className).toContain('mt-1');
    expect(p?.textContent?.trim()).toBe('This field is required.');

    ctrl.setValue('valid');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('p')).toBeNull();
  });
});
