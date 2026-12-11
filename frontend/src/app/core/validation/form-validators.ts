import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, FormGroup, ValidationErrors, ValidatorFn } from '@angular/forms';
import { I18nService } from '../i18n/i18n.service';
import { ApiProblemDetails } from '../models/api.models';

const OPTIONAL_PHONE_REGEX = /^\+?[0-9\s\-()]{7,30}$/;
const CARD_ALLOWED_CHARS_REGEX = /^[\d\s-]+$/;
const CARD_EXPIRY_REGEX = /^(0[1-9]|1[0-2])\/(\d{2})$/;
const ONE_MINUTE_MS = 60_000;

export const trimmedRequired: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value = control.value;
  if (value === null || value === undefined) {
    return { required: true };
  }
  if (typeof value === 'string' && value.trim().length === 0) {
    return { required: true };
  }
  return null;
};

export function trimmedMinLength(min: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (value === null || value === undefined) {
      return null;
    }
    const trimmed = String(value).trim();
    if (trimmed.length === 0) {
      return null;
    }
    return trimmed.length < min
      ? { minlength: { requiredLength: min, actualLength: trimmed.length } }
      : null;
  };
}

export function trimmedMaxLength(max: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (value === null || value === undefined) {
      return null;
    }
    const trimmed = String(value).trim();
    if (trimmed.length === 0) {
      return null;
    }
    return trimmed.length > max
      ? { maxlength: { requiredLength: max, actualLength: trimmed.length } }
      : null;
  };
}

export const passwordComplexityValidator: ValidatorFn = (
  control: AbstractControl
): ValidationErrors | null => {
  const value = control.value;
  if (value === null || value === undefined || String(value).length === 0) {
    return null;
  }
  const password = String(value);
  const valid = /[A-Z]/.test(password) && /[a-z]/.test(password) && /[0-9]/.test(password);
  return valid ? null : { passwordComplexity: true };
};

export function matchFieldsValidator(
  sourceKey: string,
  targetKey: string,
  errorKey = 'passwordMismatch'
): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const source = control.get(sourceKey);
    const target = control.get(targetKey);
    if (!source || !target) {
      return null;
    }

    const mismatch = source.value !== target.value;
    syncManagedErrors(target, [errorKey], mismatch ? { [errorKey]: true } : {});
    return mismatch ? { [errorKey]: true } : null;
  };
}

export function differentFromValidator(
  otherKey: string,
  errorKey = 'newPasswordMustDiffer'
): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const other = control.parent?.get(otherKey);
    if (!other) {
      return null;
    }

    const currentVal = control.value;
    const otherVal = other.value;
    if (
      currentVal === null ||
      currentVal === undefined ||
      currentVal === '' ||
      otherVal === null ||
      otherVal === undefined ||
      otherVal === ''
    ) {
      return null;
    }

    return currentVal === otherVal ? { [errorKey]: true } : null;
  };
}

export const optionalPhoneValidator: ValidatorFn = (
  control: AbstractControl
): ValidationErrors | null => {
  const value = control.value;
  if (value === null || value === undefined) {
    return null;
  }
  const trimmed = String(value).trim();
  if (trimmed.length === 0) {
    return null;
  }
  return OPTIONAL_PHONE_REGEX.test(trimmed) ? null : { phone: true };
};

export function maxDecimalPlacesValidator(maxScale = 2): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (value === null || value === undefined || value === '') {
      return null;
    }

    const raw = String(value).trim();
    if (raw.length === 0) {
      return null;
    }

    const num = Number(raw);
    if (!Number.isFinite(num)) {
      return null;
    }

    if (/^-?\d+(\.\d+)?$/.test(raw)) {
      const fractional = raw.split('.')[1];
      if (fractional && fractional.length > maxScale) {
        return { maxDecimalPlaces: { maxScale } };
      }
      return null;
    }

    const rounded = Number(num.toFixed(maxScale));
    return Math.abs(num - rounded) > 1e-12 ? { maxDecimalPlaces: { maxScale } } : null;
  };
}

export const luhnCardValidator: ValidatorFn = (
  control: AbstractControl
): ValidationErrors | null => {
  const value = control.value;
  if (value === null || value === undefined) {
    return null;
  }

  const raw = String(value).trim();
  if (raw.length === 0) {
    return null;
  }

  if (!CARD_ALLOWED_CHARS_REGEX.test(raw)) {
    return { luhnCard: true };
  }

  const digits = raw.replace(/[\s-]+/g, '');
  if (digits.length < 13 || digits.length > 19) {
    return { luhnCard: true };
  }

  let sum = 0;
  let shouldDouble = false;
  for (let i = digits.length - 1; i >= 0; i--) {
    let digit = digits.charCodeAt(i) - 48;
    if (shouldDouble) {
      digit *= 2;
      if (digit > 9) {
        digit -= 9;
      }
    }
    sum += digit;
    shouldDouble = !shouldDouble;
  }

  return sum % 10 === 0 ? null : { luhnCard: true };
};

export const cardExpiryFutureValidator: ValidatorFn = (
  control: AbstractControl
): ValidationErrors | null => {
  const value = control.value;
  if (value === null || value === undefined) {
    return null;
  }

  const raw = String(value).trim();
  if (raw.length === 0) {
    return null;
  }

  const match = CARD_EXPIRY_REGEX.exec(raw);
  if (!match) {
    return { cardExpiry: true };
  }

  const month = Number(match[1]);
  const fullYear = 2000 + Number(match[2]);
  const now = new Date();
  const currentYear = now.getFullYear();
  const currentMonth = now.getMonth() + 1;

  if (fullYear < currentYear || (fullYear === currentYear && month < currentMonth)) {
    return { cardExpiry: true };
  }

  return null;
};

export const lotPricingAndScheduleValidator: ValidatorFn = (
  control: AbstractControl
): ValidationErrors | null => {
  const startCtrl = control.get('startPrice');
  const reserveCtrl = control.get('reservePrice');
  const buyNowCtrl = control.get('buyNowPrice');
  const startsAtCtrl = control.get('startsAtLocal');
  const endsAtCtrl = control.get('endsAtLocal');

  const startPrice = toFiniteNumber(startCtrl?.value);
  const reservePrice = toFiniteNumber(reserveCtrl?.value);
  const buyNowPrice = toFiniteNumber(buyNowCtrl?.value);

  const reserveErrors: Record<string, true> = {};
  const buyNowErrors: Record<string, true> = {};
  const endsAtErrors: Record<string, true> = {};
  const groupErrors: ValidationErrors = {};

  if (reservePrice !== null && startPrice !== null && reservePrice < startPrice) {
    reserveErrors['reserveBelowStart'] = true;
    groupErrors['reserveBelowStart'] = true;
  }

  if (buyNowPrice !== null && startPrice !== null && buyNowPrice <= startPrice) {
    buyNowErrors['buyNowBelowStart'] = true;
    groupErrors['buyNowBelowStart'] = true;
  }

  if (buyNowPrice !== null && reservePrice !== null && buyNowPrice < reservePrice) {
    buyNowErrors['buyNowBelowReserve'] = true;
    groupErrors['buyNowBelowReserve'] = true;
  }

  const endsAtRaw = typeof endsAtCtrl?.value === 'string' ? endsAtCtrl.value.trim() : '';
  if (endsAtRaw.length > 0) {
    const endsMs = Date.parse(endsAtRaw);
    if (!Number.isNaN(endsMs)) {
      const nowMs = Date.now();
      if (endsMs < nowMs + ONE_MINUTE_MS) {
        endsAtErrors['endsInPast'] = true;
        groupErrors['endsInPast'] = true;
      }

      const startsAtRaw =
        typeof startsAtCtrl?.value === 'string' ? startsAtCtrl.value.trim() : '';
      if (startsAtRaw.length > 0) {
        const startsMs = Date.parse(startsAtRaw);
        if (!Number.isNaN(startsMs) && endsMs < startsMs + ONE_MINUTE_MS) {
          endsAtErrors['endsBeforeStart'] = true;
          groupErrors['endsBeforeStart'] = true;
        }
      }
    }
  }

  syncManagedErrors(reserveCtrl, ['reserveBelowStart'], reserveErrors);
  syncManagedErrors(buyNowCtrl, ['buyNowBelowStart', 'buyNowBelowReserve'], buyNowErrors);
  syncManagedErrors(endsAtCtrl, ['endsBeforeStart', 'endsInPast'], endsAtErrors);

  return Object.keys(groupErrors).length > 0 ? groupErrors : null;
};

export function applyServerValidationErrors(form: FormGroup, err: unknown): string | null {
  const problem = extractProblemDetails(err);
  if (!problem) {
    return null;
  }

  const unmapped: string[] = [];
  let mappedCount = 0;

  if (problem.errors && typeof problem.errors === 'object') {
    for (const [rawKey, messages] of Object.entries(problem.errors)) {
      const msg = Array.isArray(messages)
        ? messages.find((m) => typeof m === 'string' && m.trim().length > 0)?.trim()
        : undefined;
      if (!msg) {
        continue;
      }

      const targetControl = findControlByServerKey(form, rawKey);
      if (targetControl) {
        const nextErrors: ValidationErrors = { ...(targetControl.errors ?? {}), server: msg };
        targetControl.setErrors(nextErrors);
        targetControl.markAsTouched();
        mappedCount++;
      } else {
        unmapped.push(msg);
      }
    }
  }

  if (unmapped.length > 0) {
    return unmapped.join(' ');
  }

  if (mappedCount === 0) {
    return problem.detail || problem.title || null;
  }

  return problem.detail || null;
}

export function resolveValidationMessage(
  control: AbstractControl | null,
  i18n: I18nService
): string | null {
  if (!control || !control.errors) {
    return null;
  }

  const errors = control.errors;

  if (typeof errors['server'] === 'string' && errors['server'].trim().length > 0) {
    return errors['server'];
  }

  if (errors['required']) {
    return i18n.t('validation.required');
  }

  if (errors['email']) {
    return i18n.t('validation.email');
  }

  const minLengthErr = errors['minlength'] ?? errors['minLength'];
  if (minLengthErr) {
    return i18n.t('validation.minLength', {
      min: minLengthErr.requiredLength ?? minLengthErr.min ?? ''
    });
  }

  const maxLengthErr = errors['maxlength'] ?? errors['maxLength'];
  if (maxLengthErr) {
    return i18n.t('validation.maxLength', {
      max: maxLengthErr.requiredLength ?? maxLengthErr.max ?? ''
    });
  }

  if (errors['min']) {
    return i18n.t('validation.min', { min: errors['min'].min ?? '' });
  }

  if (errors['max']) {
    return i18n.t('validation.max', { max: errors['max'].max ?? '' });
  }

  if (errors['passwordComplexity']) {
    return i18n.t('validation.passwordComplexity');
  }

  if (errors['passwordMismatch']) {
    return i18n.t('validation.passwordMismatch');
  }

  if (errors['newPasswordMustDiffer']) {
    return i18n.t('validation.newPasswordMustDiffer');
  }

  if (errors['phone']) {
    return i18n.t('validation.phone');
  }

  if (errors['maxDecimalPlaces']) {
    const maxScale =
      typeof errors['maxDecimalPlaces'] === 'object' && errors['maxDecimalPlaces'] !== null
        ? (errors['maxDecimalPlaces'] as { maxScale?: number }).maxScale ?? 2
        : 2;
    return i18n.t('validation.maxDecimalPlaces', { max: maxScale });
  }

  if (errors['luhnCard']) {
    return i18n.t('validation.luhnCard');
  }

  if (errors['cardExpiry']) {
    return i18n.t('validation.cardExpiry');
  }

  if (errors['reserveBelowStart']) {
    return i18n.t('validation.reserveBelowStart');
  }

  if (errors['buyNowBelowStart']) {
    return i18n.t('validation.buyNowBelowStart');
  }

  if (errors['buyNowBelowReserve']) {
    return i18n.t('validation.buyNowBelowReserve');
  }

  if (errors['endsInPast']) {
    return i18n.t('validation.endsInPast');
  }

  if (errors['endsBeforeStart']) {
    return i18n.t('validation.endsBeforeStart');
  }

  if (errors['pattern']) {
    return i18n.t('validation.pattern');
  }

  const firstKey = Object.keys(errors)[0];
  if (!firstKey) {
    return null;
  }

  const candidateKey = `validation.${firstKey}`;
  const rawParams = errors[firstKey];
  const params =
    rawParams && typeof rawParams === 'object'
      ? (rawParams as Record<string, string | number>)
      : undefined;
  const translated = i18n.t(candidateKey, params);
  if (translated !== candidateKey) {
    return translated;
  }

  if (typeof rawParams === 'string' && rawParams.trim().length > 0) {
    return rawParams;
  }

  return i18n.t('common.errorGeneric');
}

function toFiniteNumber(value: unknown): number | null {
  if (value === null || value === undefined || value === '') {
    return null;
  }
  const num = typeof value === 'number' ? value : Number(value);
  return Number.isFinite(num) ? num : null;
}

function syncManagedErrors(
  control: AbstractControl | null,
  managedKeys: string[],
  activeErrors: Record<string, true>
): void {
  if (!control) {
    return;
  }

  const current = control.errors;
  let changed = false;

  for (const key of managedKeys) {
    const hasCurrent = Boolean(current && key in current);
    const hasNext = key in activeErrors;
    if (hasCurrent !== hasNext) {
      changed = true;
      break;
    }
  }

  if (!changed) {
    return;
  }

  const next: ValidationErrors = current ? { ...current } : {};
  for (const key of managedKeys) {
    if (key in activeErrors) {
      next[key] = activeErrors[key];
    } else {
      delete next[key];
    }
  }

  control.setErrors(Object.keys(next).length > 0 ? next : null);
}

function extractProblemDetails(err: unknown): ApiProblemDetails | null {
  if (!err || typeof err !== 'object') {
    return null;
  }

  if (err instanceof HttpErrorResponse) {
    return err.error && typeof err.error === 'object' ? (err.error as ApiProblemDetails) : null;
  }

  const maybeWrapped = err as { error?: unknown };
  if (
    maybeWrapped.error &&
    typeof maybeWrapped.error === 'object' &&
    !Array.isArray(maybeWrapped.error)
  ) {
    return maybeWrapped.error as ApiProblemDetails;
  }

  return err as ApiProblemDetails;
}

function findControlByServerKey(form: FormGroup, rawKey: string): AbstractControl | null {
  const key = rawKey.trim();
  if (!key) {
    return null;
  }

  const direct = form.get(key);
  if (direct) {
    return direct;
  }

  const camelPath = key
    .split('.')
    .map((segment) => toCamelCase(segment))
    .join('.');
  const byCamel = form.get(camelPath);
  if (byCamel) {
    return byCamel;
  }

  const lowerPath = key
    .split('.')
    .map((segment) => segment.toLowerCase())
    .join('.');
  return form.get(lowerPath);
}

function toCamelCase(segment: string): string {
  if (!segment) {
    return segment;
  }
  if (/^[A-Z0-9]+$/.test(segment)) {
    return segment.toLowerCase();
  }
  return segment.charAt(0).toLowerCase() + segment.slice(1);
}
