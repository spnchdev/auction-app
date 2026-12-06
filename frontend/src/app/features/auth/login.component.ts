import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiProblemDetails } from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, TranslatePipe],
  template: `
    <div class="mx-auto max-w-md px-4 py-14">
      <div class="rounded-lg border border-stone-200 bg-white p-6 sm:p-8">
        <h1 class="font-display mb-6 text-2xl font-semibold text-stone-950">
          {{ 'auth.loginTitle' | translate }}
        </h1>

        @if (errorMessage()) {
          <div class="mb-4 rounded border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-800">
            {{ errorMessage() }}
          </div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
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
              {{ 'auth.password' | translate }}
            </label>
            <input
              type="password"
              formControlName="password"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm text-stone-950 focus:border-emerald-800 focus:outline-none"
            />
          </div>

          <button
            type="submit"
            [disabled]="form.invalid || submitting()"
            class="w-full rounded bg-emerald-800 px-4 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-emerald-900 disabled:opacity-50"
          >
            {{ 'auth.signIn' | translate }}
          </button>
        </form>

        <p class="mt-6 border-t border-stone-100 pt-4 text-center text-sm text-stone-600">
          {{ 'auth.noAccount' | translate }}
          <a routerLink="/register" class="font-semibold text-emerald-800 hover:underline">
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
    if (this.form.invalid || this.submitting()) return;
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
        const problem = err.error as ApiProblemDetails | undefined;
        this.errorMessage.set(problem?.detail || this.i18n.t('auth.invalidCredentials'));
        this.submitting.set(false);
      }
    });
  }
}
