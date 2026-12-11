import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { AuthService } from '../../core/services/auth.service';
import { applyServerValidationErrors } from '../../core/validation/form-validators';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, TranslatePipe, FieldErrorComponent],
  template: `
    <div class="mx-auto max-w-md px-4 py-14">
      <div class="rounded-sm border border-[#E5E0D8] bg-white p-7 sm:p-8">
        <h1 class="font-display mb-6 text-2xl font-medium text-[#171614]">
          {{ 'auth.loginTitle' | translate }}
        </h1>

        @if (errorMessage()) {
          <div class="mb-4 rounded-sm border border-[#9A3412]/30 bg-[#FEF2F2] px-3 py-2 text-sm text-[#9A3412]">
            {{ errorMessage() }}
          </div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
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
              {{ 'auth.password' | translate }}
            </label>
            <input
              type="password"
              formControlName="password"
              class="w-full rounded-sm border border-[#D6D0C4] bg-white px-3 py-2 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
            />
            <app-field-error [control]="form.controls.password" />
          </div>

          <button
            type="submit"
            [disabled]="form.invalid || submitting()"
            class="w-full rounded-sm bg-[#14532D] px-4 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-[#0F3D21] disabled:opacity-50"
          >
            {{ 'auth.signIn' | translate }}
          </button>
        </form>

        <p class="mt-6 border-t border-[#E5E0D8] pt-4 text-center text-sm text-[#6B655D]">
          {{ 'auth.noAccount' | translate }}
          <a routerLink="/register" class="font-semibold text-[#14532D] hover:underline">
            {{ 'nav.register' | translate }}
          </a>
        </p>
      </div>
    </div>
  `
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly i18n = inject(I18nService);

  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.submitting()) return;
    this.submitting.set(true);
    this.errorMessage.set(null);

    const { email, password } = this.form.getRawValue();
    this.auth.login(email, password).subscribe({
      next: () => {
        const rawReturn = this.route.snapshot.queryParamMap.get('returnUrl') ?? '';
        const safeReturn = /^\/(?!\/)/.test(rawReturn) ? rawReturn : '/catalog';
        void this.router.navigateByUrl(safeReturn);
      },
      error: (err: HttpErrorResponse) => {
        const generalMessage = applyServerValidationErrors(this.form, err);
        const hasFieldServerErrors = Object.values(this.form.controls).some((c) =>
          c.hasError('server')
        );
        if (generalMessage) {
          this.errorMessage.set(generalMessage);
        } else if (!hasFieldServerErrors) {
          this.errorMessage.set(this.i18n.t('auth.invalidCredentials'));
        }
        this.submitting.set(false);
      }
    });
  }
}
