import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { I18nService } from '../i18n/i18n.service';
import {
  applyServerValidationErrors,
  cardExpiryFutureValidator,
  differentFromValidator,
  lotPricingAndScheduleValidator,
  luhnCardValidator,
  matchFieldsValidator,
  maxDecimalPlacesValidator,
  optionalPhoneValidator,
  passwordComplexityValidator,
  resolveValidationMessage,
  trimmedMaxLength,
  trimmedMinLength,
  trimmedRequired
} from './form-validators';

describe('form-validators', () => {
  let i18n: I18nService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
    i18n = TestBed.inject(I18nService);
    i18n.setLanguage('en');
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('trimmedRequired rejects null, empty, and whitespace-only values', () => {
    expect(trimmedRequired(new FormControl(null))).toEqual({ required: true });
    expect(trimmedRequired(new FormControl(''))).toEqual({ required: true });
    expect(trimmedRequired(new FormControl('   \t\n  '))).toEqual({ required: true });
    expect(trimmedRequired(new FormControl('  ok  '))).toBeNull();
    expect(trimmedRequired(new FormControl(0))).toBeNull();
  });

  it('trimmedMinLength and trimmedMaxLength validate trimmed lengths and allow empty values', () => {
    const minCtrl = new FormControl('  ab  ', [trimmedMinLength(3)]);
    expect(minCtrl.errors).toEqual({ minlength: { requiredLength: 3, actualLength: 2 } });
    minCtrl.setValue('  abc  ');
    expect(minCtrl.errors).toBeNull();
    minCtrl.setValue('   ');
    expect(minCtrl.errors).toBeNull();

    const maxCtrl = new FormControl('  abcdef  ', [trimmedMaxLength(5)]);
    expect(maxCtrl.errors).toEqual({ maxlength: { requiredLength: 5, actualLength: 6 } });
    maxCtrl.setValue('  abcde  ');
    expect(maxCtrl.errors).toBeNull();
  });

  it('passwordComplexityValidator requires uppercase, lowercase, and digit', () => {
    expect(passwordComplexityValidator(new FormControl(''))).toBeNull();
    expect(passwordComplexityValidator(new FormControl('lowercase1'))).toEqual({
      passwordComplexity: true
    });
    expect(passwordComplexityValidator(new FormControl('UPPERCASE1'))).toEqual({
      passwordComplexity: true
    });
    expect(passwordComplexityValidator(new FormControl('NoDigitsHere'))).toEqual({
      passwordComplexity: true
    });
    expect(passwordComplexityValidator(new FormControl('ValidPass1'))).toBeNull();
  });

  it('matchFieldsValidator sets and clears error on target control without clobbering existing errors', () => {
    const group = new FormGroup(
      {
        password: new FormControl('Secret123'),
        confirmPassword: new FormControl('', [trimmedRequired])
      },
      { validators: [matchFieldsValidator('password', 'confirmPassword')] }
    );

    expect(group.hasError('passwordMismatch')).toBeTrue();
    expect(group.controls.confirmPassword.errors).toEqual({
      required: true,
      passwordMismatch: true
    });
    expect(resolveValidationMessage(group.controls.confirmPassword, i18n)).toBe(
      i18n.t('validation.required')
    );

    group.controls.confirmPassword.setValue('Different123');
    expect(group.controls.confirmPassword.errors).toEqual({ passwordMismatch: true });
    expect(resolveValidationMessage(group.controls.confirmPassword, i18n)).toBe(
      i18n.t('validation.passwordMismatch')
    );

    group.controls.confirmPassword.setValue('Secret123');
    expect(group.errors).toBeNull();
    expect(group.controls.confirmPassword.errors).toBeNull();
  });

  it('differentFromValidator rejects matching values and allows differing values', () => {
    const group = new FormGroup({
      currentPassword: new FormControl('OldPass123'),
      newPassword: new FormControl('', [differentFromValidator('currentPassword')])
    });

    group.controls.newPassword.setValue('OldPass123');
    expect(group.controls.newPassword.errors).toEqual({ newPasswordMustDiffer: true });
    group.controls.newPassword.setValue('NewPass123');
    expect(group.controls.newPassword.errors).toBeNull();
  });

  it('optionalPhoneValidator allows empty and validates phone pattern', () => {
    expect(optionalPhoneValidator(new FormControl(''))).toBeNull();
    expect(optionalPhoneValidator(new FormControl('  '))).toBeNull();
    expect(optionalPhoneValidator(new FormControl('+380 (67) 123-45-67'))).toBeNull();
    expect(optionalPhoneValidator(new FormControl('123'))).toEqual({ phone: true });
    expect(optionalPhoneValidator(new FormControl('abc12345'))).toEqual({ phone: true });
  });

  it('maxDecimalPlacesValidator checks decimal precision', () => {
    const validator = maxDecimalPlacesValidator(2);
    expect(validator(new FormControl(null))).toBeNull();
    expect(validator(new FormControl(100))).toBeNull();
    expect(validator(new FormControl(100.25))).toBeNull();
    expect(validator(new FormControl('100.25'))).toBeNull();
    expect(validator(new FormControl(100.123))).toEqual({ maxDecimalPlaces: { maxScale: 2 } });
    expect(validator(new FormControl('100.123'))).toEqual({ maxDecimalPlaces: { maxScale: 2 } });
  });

  it('luhnCardValidator validates characters, length 13-19, and Luhn checksum', () => {
    expect(luhnCardValidator(new FormControl(''))).toBeNull();
    expect(luhnCardValidator(new FormControl('4242 4242 4242 4242'))).toBeNull();
    expect(luhnCardValidator(new FormControl('4242-4242-4242-4242'))).toBeNull();
    expect(luhnCardValidator(new FormControl('4242 4242 4242 4243'))).toEqual({ luhnCard: true });
    expect(luhnCardValidator(new FormControl('424242424242'))).toEqual({ luhnCard: true });
    expect(luhnCardValidator(new FormControl('4242abcd42424242'))).toEqual({ luhnCard: true });
  });

  it('cardExpiryFutureValidator validates MM/YY and rejects past months', () => {
    const now = new Date();
    const currentMonth = String(now.getMonth() + 1).padStart(2, '0');
    const currentYear = String(now.getFullYear() % 100).padStart(2, '0');
    const nextYear = String((now.getFullYear() + 1) % 100).padStart(2, '0');
    const prevYear = String((now.getFullYear() - 1) % 100).padStart(2, '0');

    expect(cardExpiryFutureValidator(new FormControl(`${currentMonth}/${currentYear}`))).toBeNull();
    expect(cardExpiryFutureValidator(new FormControl(`01/${nextYear}`))).toBeNull();
    expect(cardExpiryFutureValidator(new FormControl(`12/${prevYear}`))).toEqual({
      cardExpiry: true
    });
    expect(cardExpiryFutureValidator(new FormControl('13/29'))).toEqual({ cardExpiry: true });
    expect(cardExpiryFutureValidator(new FormControl('12-29'))).toEqual({ cardExpiry: true });
  });

  it('lotPricingAndScheduleValidator checks pricing and schedule invariants without clobbering', () => {
    const futureStart = toLocalInput(Date.now() + 2 * 3600_000);
    const validEnd = toLocalInput(Date.now() + 5 * 3600_000);
    const beforeStartEnd = toLocalInput(Date.now() + 3600_000);
    const pastEnd = toLocalInput(Date.now() - 3600_000);

    const group = new FormGroup(
      {
        startPrice: new FormControl(100, [Validators.required, Validators.min(1)]),
        reservePrice: new FormControl<number | null>(80, [Validators.min(1)]),
        buyNowPrice: new FormControl<number | null>(100),
        startsAtLocal: new FormControl(futureStart),
        endsAtLocal: new FormControl(beforeStartEnd)
      },
      { validators: [lotPricingAndScheduleValidator] }
    );

    expect(group.controls.reservePrice.errors).toEqual({ reserveBelowStart: true });
    expect(group.controls.buyNowPrice.errors).toEqual({ buyNowBelowStart: true });
    expect(group.controls.endsAtLocal.errors).toEqual({ endsBeforeStart: true });

    group.patchValue({
      reservePrice: 150,
      buyNowPrice: 140,
      endsAtLocal: pastEnd
    });
    expect(group.controls.reservePrice.errors).toBeNull();
    expect(group.controls.buyNowPrice.errors).toEqual({ buyNowBelowReserve: true });
    expect(group.controls.endsAtLocal.errors).toEqual({
      endsInPast: true,
      endsBeforeStart: true
    });

    group.patchValue({
      buyNowPrice: 200,
      endsAtLocal: validEnd
    });
    expect(group.errors).toBeNull();
    expect(group.controls.buyNowPrice.errors).toBeNull();
    expect(group.controls.endsAtLocal.errors).toBeNull();
  });

  it('applyServerValidationErrors maps PascalCase fields to camelCase controls and returns unmapped message', () => {
    const form = new FormGroup({
      email: new FormControl('user@example.com'),
      cvv: new FormControl('123')
    });

    const err = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        errors: {
          Email: ['Email is already registered.'],
          CVV: ['Invalid security code.'],
          General: ['Account is temporarily locked.']
        }
      }
    });

    const generalMsg = applyServerValidationErrors(form, err);
    expect(form.controls.email.errors).toEqual({ server: 'Email is already registered.' });
    expect(form.controls.email.touched).toBeTrue();
    expect(form.controls.cvv.errors).toEqual({ server: 'Invalid security code.' });
    expect(resolveValidationMessage(form.controls.email, i18n)).toBe(
      'Email is already registered.'
    );
    expect(generalMsg).toBe('Account is temporarily locked.');
  });

  it('resolveValidationMessage resolves built-in and custom keys in EN and UK', () => {
    const ctrl = new FormControl('', [trimmedRequired]);
    expect(resolveValidationMessage(ctrl, i18n)).toBe('This field is required.');

    i18n.setLanguage('uk');
    expect(resolveValidationMessage(ctrl, i18n)).toBe("Це поле є обов'язковим.");
  });
});

function toLocalInput(ms: number): string {
  const d = new Date(ms);
  const offset = d.getTimezoneOffset() * 60_000;
  return new Date(d.getTime() - offset).toISOString().slice(0, 16);
}
