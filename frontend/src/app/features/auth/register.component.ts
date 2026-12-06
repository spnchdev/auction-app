import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiProblemDetails } from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, TranslatePipe],
  template: `
    <div class="mx-auto max-w-md px-4 py-12">
      <div class="rounded-lg border border-stone-200 bg-white p-6 sm:p-8">
        <h1 class="font-display mb-6 text-2xl font-semibold text-stone-950">
          {{ 'auth.registerTitle' | translate }}
        </h1>

        @if (errorMessage()) {
          <div class="mb-4 rounded border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-800">
            {{ errorMessage() }}
          </div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'auth.fullName' | translate }}
            </label>
            <input
              type="text"
              formControlName="fullName"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm text-stone-950 focus:border-emerald-800 focus:outline-none"
            />
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'auth.email' | translate }}
            </label>
            <input
              type="email"
              formControlName="email"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm text-stone-950 focus:border-emerald-800 focus:outline-none"
            />
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'auth.phone' | translate }}
            </label>
            <input
              type="text"
              formControlName="phone"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm text-stone-950 focus:border-emerald-800 focus:outline-none"
            />
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'auth.password' | translate }}
            </label>
            <input
              type="password"
              formControlName="password"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm text-stone-950 focus:border-emerald-800 focus:outline-none"
            />
            <p class="mt-1 text-xs text-stone-500">{{ 'auth.passwordHint' | translate }}</p>
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'auth.confirmPassword' | translate }}
            </label>
            <input
              type="password"
              formControlName="confirmPassword"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm text-stone-950 focus:border-emerald-800 focus:outline-none"
            />
          </div>

          <button
            type="submit"
            [disabled]="form.invalid || submitting()"
            class="w-full rounded bg-emerald-800 px-4 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-emerald-900 disabled:opacity-50"
          >
            {{ 'auth.createAccount' | translate }}
          </button>
        </form>

        <p class="mt-6 border-t border-stone-100 pt-4 text-center text-sm text-stone-600">
          {{ 'auth.hasAccount' | translate }}
          <a routerLink="/login" class="font-semibold text-emerald-800 hover:underline">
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

  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    phone: [''],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required]]
  });

  submit(): void {
    if (this.form.invalid || this.submitting()) return;

    const { fullName, email, phone, password, confirmPassword } = this.form.getRawValue();
    if (password !== confirmPassword) {
      this.errorMessage.set(this.i18n.t('auth.passwordMismatch'));
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.auth
      .register({ email, password, fullName, phone: phone || null })
      .pipe(switchMap(() => this.auth.login(email, password)))
      .subscribe({
        next: () => void this.router.navigate(['/profile']),
        error: (err: HttpErrorResponse) => {
          const problem = err.error as ApiProblemDetails | undefined;
          this.errorMessage.set(problem?.detail || this.i18n.t('auth.registerFailed'));
          this.submitting.set(false);
        }
      });
  }
}
