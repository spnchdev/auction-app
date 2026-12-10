import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, effect, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiProblemDetails, InvoiceDetailDto } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';
import {
  applyServerValidationErrors,
  cardExpiryFutureValidator,
  luhnCardValidator,
  trimmedMaxLength,
  trimmedMinLength,
  trimmedRequired
} from '../../core/validation/form-validators';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

@Component({
  selector: 'app-payment',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, TranslatePipe, FieldErrorComponent],
  template: `
    <div class="mx-auto max-w-2xl px-4 py-10 sm:px-6">
      <h1 class="font-display mb-6 text-3xl font-medium text-[#171614]">
        {{ 'payment.title' | translate }}
      </h1>

      @if (loading()) {
        <div class="py-12 text-center text-sm text-[#6B655D]">{{ 'common.loading' | translate }}</div>
      } @else {
        @if (invoice(); as inv) {
          <div class="mb-6 rounded-sm border border-[#E5E0D8] bg-white p-5">
            <h2 class="mb-3 text-xs font-bold uppercase tracking-wider text-stone-600">
              {{ 'payment.orderSummary' | translate }}
            </h2>
            <div class="space-y-2 text-sm">
              <div class="flex justify-between">
                <span class="text-stone-600">{{ 'invoices.lot' | translate }}</span>
                <span class="font-semibold text-stone-950">{{ inv.lotTitle }}</span>
              </div>
              <div class="flex justify-between">
                <span class="text-stone-600">{{ 'invoices.finalBid' | translate }}</span>
                <span class="font-mono tabular-nums">\${{ inv.finalBidAmount | number: '1.2-2' }}</span>
              </div>
              <div class="flex justify-between">
                <span class="text-stone-600">{{ 'invoices.fee' | translate }}</span>
                <span class="font-mono tabular-nums">\${{ inv.platformFee | number: '1.2-2' }}</span>
              </div>
              <div class="flex justify-between border-t border-stone-300 pt-2 text-base font-bold text-stone-950">
                <span>{{ 'invoices.total' | translate }}</span>
                <span class="font-mono tabular-nums">\${{ inv.totalAmount | number: '1.2-2' }}</span>
              </div>
            </div>
          </div>

          @if (inv.status !== 'Unpaid') {
            <div class="rounded-lg border border-emerald-200 bg-emerald-50 p-6 text-sm text-emerald-900">
              <p class="font-semibold">{{ 'payment.alreadyPaid' | translate }}</p>
              <a routerLink="/profile/invoices" class="mt-3 inline-block font-semibold underline">
                {{ 'nav.invoices' | translate }}
              </a>
            </div>
          } @else {
            @if (errorMessage()) {
              <div class="mb-4 rounded border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800">
                {{ errorMessage() }}
              </div>
            }

            <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4 rounded-lg border border-stone-200 bg-white p-6">
              <div>
                <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
                  {{ 'payment.cardholder' | translate }}
                </label>
                <input
                  type="text"
                  formControlName="cardholderName"
                  class="w-full rounded border border-stone-300 px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
                />
                <app-field-error [control]="form.controls.cardholderName" />
              </div>

              <div>
                <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
                  {{ 'auth.email' | translate }}
                </label>
                <input
                  type="email"
                  formControlName="email"
                  class="w-full rounded border border-stone-300 px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
                />
                <app-field-error [control]="form.controls.email" />
              </div>

              <div>
                <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
                  {{ 'payment.cardNumber' | translate }}
                </label>
                <input
                  type="text"
                  formControlName="cardNumber"
                  placeholder="4242 4242 4242 4242"
                  class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
                />
                <app-field-error [control]="form.controls.cardNumber" />
              </div>

              <div class="grid grid-cols-2 gap-4">
                <div>
                  <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
                    {{ 'payment.expiry' | translate }}
                  </label>
                  <input
                    type="text"
                    formControlName="expiry"
                    placeholder="12/28"
                    class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
                  />
                  <app-field-error [control]="form.controls.expiry" />
                </div>
                <div>
                  <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
                    {{ 'payment.cvv' | translate }}
                  </label>
                  <input
                    type="password"
                    formControlName="cvv"
                    placeholder="123"
                    class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
                  />
                  <app-field-error [control]="form.controls.cvv" />
                </div>
              </div>

              <p class="text-xs text-stone-500">{{ 'payment.pciNotice' | translate }}</p>

              <div class="flex justify-end gap-3 border-t border-stone-100 pt-4">
                <a routerLink="/profile/invoices" class="rounded border border-stone-300 px-4 py-2 text-sm font-semibold text-stone-800">
                  {{ 'create.cancel' | translate }}
                </a>
                <button
                  type="submit"
                  [disabled]="form.invalid || submitting()"
                  class="rounded-sm bg-[#14532D] px-5 py-2 text-sm font-semibold text-white transition-colors hover:bg-[#0F3D21] disabled:opacity-50"
                >
                  {{ 'payment.confirm' | translate }}
                </button>
              </div>
            </form>
          }
        } @else {
          <div class="rounded-lg border border-red-200 bg-red-50 p-6 text-sm text-red-800">
            {{ errorMessage() || ('common.errorGeneric' | translate) }}
          </div>
        }
      }
    </div>
  `
})
export class PaymentComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(I18nService);

  readonly invoice = signal<InvoiceDetailDto | null>(null);
  readonly loading = signal(true);
  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  private invoiceId = '';

  readonly form = this.fb.nonNullable.group({
    cardholderName: ['', [trimmedRequired, trimmedMinLength(2), trimmedMaxLength(150)]],
    email: ['', [trimmedRequired, Validators.email, Validators.maxLength(255)]],
    cardNumber: ['', [trimmedRequired, luhnCardValidator]],
    expiry: ['', [trimmedRequired, cardExpiryFutureValidator]],
    cvv: ['', [Validators.required, Validators.pattern(/^\d{3,4}$/)]]
  });

  constructor() {
    effect(() => {
      const profile = this.auth.profile();
      if (profile && !this.form.controls.cardholderName.value) {
        this.form.patchValue({ cardholderName: profile.fullName, email: profile.email });
      }
    });
  }

  ngOnInit(): void {
    this.invoiceId = this.route.snapshot.paramMap.get('id') ?? '';
    this.api.getInvoiceById(this.invoiceId).subscribe({
      next: (inv) => {
        this.invoice.set(inv);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        const problem = err.error as ApiProblemDetails | undefined;
        this.errorMessage.set(problem?.detail || this.i18n.t('common.errorGeneric'));
        this.loading.set(false);
      }
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.submitting()) return;
    this.submitting.set(true);
    this.errorMessage.set(null);

    this.api.payInvoice(this.invoiceId, this.form.getRawValue()).subscribe({
      next: () => {
        this.auth.refreshProfile().subscribe();
        this.toast.show(this.i18n.t('toast.paymentSuccess'), 'success');
        void this.router.navigate(['/profile/invoices']);
      },
      error: (err: HttpErrorResponse) => {
        const generalMessage = applyServerValidationErrors(this.form, err);
        const hasFieldServerErrors = Object.values(this.form.controls).some((c) =>
          c.hasError('server')
        );
        if (generalMessage) {
          this.errorMessage.set(generalMessage);
        } else if (!hasFieldServerErrors) {
          this.errorMessage.set(this.i18n.t('common.errorGeneric'));
        }
        this.submitting.set(false);
      }
    });
  }
}
