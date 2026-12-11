import { CommonModule } from '@angular/common';
import { Component, inject, input } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { I18nService } from '../../core/i18n/i18n.service';
import { resolveValidationMessage } from '../../core/validation/form-validators';

@Component({
  selector: 'app-field-error',
  standalone: true,
  imports: [CommonModule],
  template: `
    @if (message(); as msg) {
      <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ msg }}</p>
    }
  `
})
export class FieldErrorComponent {
  private readonly i18n = inject(I18nService);
  readonly control = input<AbstractControl | null>(null);

  message(): string | null {
    const ctrl = this.control();
    if (!ctrl || !ctrl.invalid || (!ctrl.dirty && !ctrl.touched)) {
      return null;
    }
    return resolveValidationMessage(ctrl, this.i18n);
  }
}
