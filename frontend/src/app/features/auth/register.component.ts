import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { AuthService } from '../../core/services/auth.service';
import {
  applyServerValidationErrors,
  matchFieldsValidator,
  optionalPhoneValidator,
  passwordComplexityValidator,
  trimmedMaxLength,
  trimmedMinLength,
  trimmedRequired
} from '../../core/validation/form-validators';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, TranslatePipe, FieldErrorComponent],
  template: `
    <div class="mx-auto max-w-md px-4 py-12">
      <div class="rounded-sm border border-[#E5E0D8] bg-white p-7 sm:p-8">
        <h1 class="font-display mb-6 text-2xl font-medium text-[#171614]">
          {{ 'auth.registerTitle' | translate }}
        </h1>

        @if (errorMessage()) {
          <div class="mb-4 rounded-sm border border-[#9A3412]/30 bg-[#FEF2F2] px-3 py-2 text-sm text-[#9A3412]">
            {{ errorMessage() }}
          </div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
          <div>
            <label class="mb-1 block font-mono text-[11px] font-semibold uppercase tracking-wider text-[#6B655D]">
              {{ 'auth.fullName' | translate }}
            </label>
            <input
              type="text"
              formControlName="fullName"
              class="w-full rounded-sm border border-[#D6D0C4] bg-white px-3 py-2 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
            />
            <app-field-error [control]="form.controls.fullName" />
          </div>

          <div>
            <label class="mb-1 block font-mono text-[11px] font-semibold uppercase tracking-wider text-[#6B655D]">
              {{ 'auth.email' | translate }}
            </label>
            <input
              type="email"
              formControlName="email"
              class="w-full rounded-sm border border-[#D6D0C4] bg-white px-3 py-2 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
            />
            <app-field-error [control]="form.controls.email" />
          </div>

          <div>
            <label class="mb-1 block font-mono text-[11px] font-semibold uppercase tracking-wider text-[#6B655D]">
              {{ 'auth.phone' | translate }}
            </label>
            <input
              type="text"
              formControlName="phone"
              class="w-full rounded-sm border border-[#D6D0C4] bg-white px-3 py-2 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
            />
            <app-field-error [control]="form.controls.phone" />
          </div>

          <div>
            <label class="mb-1 block font-mono text-[11px] font-semibold uppercase tracking-wider text-[#6B655D]">
              {{ 'auth.password' | translate }}
            </label>
            <input
              type="password"
              formControlName="password"
              class="w-full rounded-sm border border-[#D6D0C4] bg-white px-3 py-2 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
            />
            <app-field-error [control]="form.controls.password" />
            <p class="mt-1 text-xs text-[#6B655D]">{{ 'auth.passwordHint' | translate }}</p>
          </div>

          <div>
            <label class="mb-1 block font-mono text-[11px] font-semibold uppercase tracking-wider text-[#6B655D]">
              {{ 'auth.confirmPassword' | translate }}
            </label>
            <input
              type="password"
              formControlName="confirmPassword"
              class="w-full rounded-sm border border-[#D6D0C4] bg-white px-3 py-2 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
            />
            <app-field-error [control]="form.controls.confirmPassword" />
          </div>

          <button
            type="submit"
            [disabled]="form.invalid || submitting()"
            class="w-full rounded-sm bg-[#14532D] px-4 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-[#0F3D21] disabled:opacity-50"
          >
            {{ 'auth.createAccount' | translate }}
          </button>
        </form>

        <p class="mt-6 border-t border-[#E5E0D8] pt-4 text-center text-sm text-[#6B655D]">
          {{ 'auth.hasAccount' | translate }}
          <a routerLink="/login" class="font-semibold text-[#14532D] hover:underline">
            {{ 'nav.login' | translate }}
          </a>
        </p>
      </div>
    </div>
  `
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly i18n = inject(I18nService);

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group(
    {
      fullName: ['', [trimmedRequired, trimmedMinLength(2), trimmedMaxLength(150)]],
      email: ['', [trimmedRequired, Validators.email, Validators.maxLength(255)]],
      phone: ['', [optionalPhoneValidator]],
      password: [
        '',
        [
          Validators.required,
          Validators.minLength(8),
          Validators.maxLength(128),
          passwordComplexityValidator
        ]
      ],
      confirmPassword: ['', [Validators.required]]
    },
    { validators: [matchFieldsValidator('password', 'confirmPassword')] }
  );

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.submitting()) return;

    const { fullName, email, phone, password } = this.form.getRawValue();

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.auth
      .register({ email, password, fullName, phone: phone || null })
      .pipe(switchMap(() => this.auth.login(email, password)))
      .subscribe({
        next: () => void this.router.navigate(['/profile']),
        error: (err: HttpErrorResponse) => {
          const generalMessage = applyServerValidationErrors(this.form, err);
          const hasFieldServerErrors = Object.values(this.form.controls).some((c) =>
            c.hasError('server')
          );
          if (generalMessage) {
            this.errorMessage.set(generalMessage);
          } else if (!hasFieldServerErrors) {
            this.errorMessage.set(this.i18n.t('auth.registerFailed'));
          }
          this.submitting.set(false);
        }
      });
  }
}
