import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import {
  ApiProblemDetails,
  InvoiceDetailDto,
  InvoiceSummaryDto
} from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';

const TRACKING_NUMBER_REGEX = /^[A-Za-z0-9\-\s_]+$/;

@Component({
  selector: 'app-invoices',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe],
  template: `
    <div class="mx-auto max-w-6xl px-4 py-10 sm:px-6 lg:px-8">
      <div class="mb-6 border-b border-[#E5E0D8] pb-4">
        <h1 class="font-display text-3xl font-medium text-[#171614]">
          {{ 'invoices.title' | translate }}
        </h1>
      </div>

      @if (loading()) {
        <div class="py-12 text-center text-sm text-stone-500">{{ 'common.loading' | translate }}</div>
      } @else if (invoices().length === 0) {
        <div class="rounded-lg border border-stone-200 bg-white p-10 text-center text-sm text-stone-500">
          {{ 'invoices.empty' | translate }}
        </div>
      } @else {
        <div class="overflow-x-auto rounded-lg border border-stone-200 bg-white">
          <table class="w-full text-left text-sm">
            <thead class="border-b border-stone-200 bg-stone-100 text-xs uppercase tracking-wider text-stone-600">
              <tr>
                <th class="whitespace-nowrap px-4 py-3">{{ 'invoices.number' | translate }}</th>
                <th class="whitespace-nowrap px-4 py-3">{{ 'invoices.lot' | translate }}</th>
                <th class="whitespace-nowrap px-4 py-3">{{ 'invoices.role' | translate }}</th>
                <th class="whitespace-nowrap px-4 py-3">{{ 'invoices.finalBid' | translate }}</th>
                <th class="whitespace-nowrap px-4 py-3">{{ 'invoices.fee' | translate }}</th>
                <th class="whitespace-nowrap px-4 py-3">{{ 'invoices.total' | translate }}</th>
                <th class="whitespace-nowrap px-4 py-3">{{ 'invoices.status' | translate }}</th>
                <th class="whitespace-nowrap px-4 py-3 text-right">{{ 'invoices.actions' | translate }}</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-stone-100">
              @for (inv of invoices(); track inv.id) {
                <tr>
                  <td class="whitespace-nowrap px-4 py-3 font-mono text-xs font-semibold text-stone-800">{{ inv.invoiceNumber }}</td>
                  <td class="px-4 py-3 font-medium text-stone-950">{{ inv.lotTitle }}</td>
                  <td class="whitespace-nowrap px-4 py-3 text-xs text-stone-600">{{ ('role.' + inv.role) | translate }}</td>
                  <td class="whitespace-nowrap px-4 py-3 font-mono tabular-nums">\${{ inv.finalBidAmount | number: '1.2-2' }}</td>
                  <td class="whitespace-nowrap px-4 py-3 font-mono text-stone-600 tabular-nums">\${{ inv.platformFee | number: '1.2-2' }}</td>
                  <td class="whitespace-nowrap px-4 py-3 font-mono font-semibold tabular-nums">\${{ inv.totalAmount | number: '1.2-2' }}</td>
                  <td class="whitespace-nowrap px-4 py-3">
                    <span class="inline-block whitespace-nowrap rounded border px-2 py-0.5 text-xs font-semibold" [class]="statusClass(inv.status)">
                      {{ ('status.' + inv.status) | translate }}
                    </span>
                  </td>
                  <td class="whitespace-nowrap px-4 py-3 text-right">
                    <div class="inline-flex items-center gap-2">
                      <button
                        type="button"
                        (click)="openDetails(inv.id)"
                        class="whitespace-nowrap rounded border border-stone-300 px-2.5 py-1.5 text-xs font-semibold text-stone-800 hover:bg-stone-100"
                      >
                        {{ 'invoices.details' | translate }}
                      </button>

                      @if (inv.role === 'Buyer' && inv.status === 'Unpaid') {
                        <a
                          [routerLink]="['/invoices', inv.id, 'pay']"
                          class="inline-block whitespace-nowrap rounded bg-emerald-800 px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-900"
                        >
                          {{ 'invoices.payNow' | translate }}
                        </a>
                      } @else if (inv.role === 'Seller' && inv.status === 'PaidInEscrow') {
                        <button
                          type="button"
                          (click)="openShipModal(inv.id)"
                          class="whitespace-nowrap rounded bg-stone-950 px-3 py-1.5 text-xs font-semibold text-white hover:bg-stone-800"
                        >
                          {{ 'invoices.shipItem' | translate }}
                        </button>
                      } @else if (inv.role === 'Buyer' && inv.status === 'Shipped') {
                        <button
                          type="button"
                          [disabled]="submitting()"
                          (click)="confirmDelivery(inv.id)"
                          class="whitespace-nowrap rounded bg-emerald-800 px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-900 disabled:opacity-50"
                        >
                          {{ 'invoices.confirmDelivery' | translate }}
                        </button>
                      }
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      @if (selectedDetail(); as detail) {
        <div class="fixed inset-0 z-50 flex items-center justify-center bg-[#171614]/50 px-4">
          <div class="animate-reveal w-full max-w-lg rounded-sm border border-[#E5E0D8] bg-white p-6">
            <div class="mb-4 flex items-center justify-between border-b border-stone-100 pb-3">
              <h2 class="font-display text-xl font-semibold text-stone-950">
                {{ 'invoices.detailsTitle' | translate }}
              </h2>
              <span class="font-mono text-xs font-semibold text-stone-600">{{ detail.invoiceNumber }}</span>
            </div>

            <div class="space-y-4 text-sm">
              <div class="rounded border border-stone-200 bg-stone-50 p-3">
                <div class="mb-1 text-xs font-bold uppercase tracking-wider text-stone-600">
                  {{ 'invoices.shippingInstructions' | translate }}
                </div>
                <p class="text-stone-800">{{ detail.shippingInstructions }}</p>
              </div>

              @if (detail.shipment; as ship) {
                <div class="rounded border border-stone-200 bg-white p-3 space-y-1">
                  <div class="text-xs font-bold uppercase tracking-wider text-stone-600">
                    {{ 'invoices.shipmentInfo' | translate }}
                  </div>
                  <div class="flex justify-between">
                    <span class="text-stone-500">{{ 'invoices.carrier' | translate }}</span>
                    <span class="font-semibold text-stone-900">{{ ship.carrier }}</span>
                  </div>
                  <div class="flex justify-between">
                    <span class="text-stone-500">{{ 'invoices.tracking' | translate }}</span>
                    <span class="font-mono font-semibold text-stone-950">{{ ship.trackingNumber }}</span>
                  </div>
                  <div class="flex justify-between">
                    <span class="text-stone-500">{{ 'invoices.shippedAt' | translate }}</span>
                    <span class="font-mono text-xs text-stone-700">{{ ship.shippedAt | date: 'medium' }}</span>
                  </div>
                  @if (ship.deliveredAt) {
                    <div class="flex justify-between">
                      <span class="text-stone-500">{{ 'invoices.deliveredAt' | translate }}</span>
                      <span class="font-mono text-xs text-emerald-800">{{ ship.deliveredAt | date: 'medium' }}</span>
                    </div>
                  }
                </div>
              }
            </div>

            <div class="mt-5 flex justify-end">
              <button
                type="button"
                (click)="selectedDetail.set(null)"
                class="rounded border border-stone-300 px-4 py-2 text-xs font-semibold text-stone-800 hover:bg-stone-100"
              >
                {{ 'invoices.close' | translate }}
              </button>
            </div>
          </div>
        </div>
      }

      @if (shippingInvoiceId(); as targetId) {
        <div class="fixed inset-0 z-50 flex items-center justify-center bg-[#171614]/50 px-4">
          <div class="animate-reveal w-full max-w-md rounded-sm border border-[#E5E0D8] bg-white p-6">
            <h2 class="font-display mb-4 text-xl font-semibold text-stone-950">
              {{ 'invoices.shipItem' | translate }}
            </h2>
            <div class="space-y-3">
              <div>
                <label class="mb-1 block text-xs font-semibold text-stone-600">{{ 'invoices.carrier' | translate }}</label>
                <input
                  type="text"
                  [(ngModel)]="carrier"
                  (ngModelChange)="carrierError.set(null)"
                  class="w-full rounded border border-stone-300 px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
                />
                @if (carrierError(); as err) {
                  <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ err }}</p>
                }
              </div>
              <div>
                <label class="mb-1 block text-xs font-semibold text-stone-600">{{ 'invoices.tracking' | translate }}</label>
                <input
                  type="text"
                  [(ngModel)]="trackingNumber"
                  (ngModelChange)="trackingError.set(null)"
                  class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm focus:border-emerald-800 focus:outline-none"
                />
                @if (trackingError(); as err) {
                  <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ err }}</p>
                }
              </div>
            </div>
            <div class="mt-5 flex justify-end gap-2">
              <button
                type="button"
                [disabled]="submitting()"
                (click)="closeShipModal()"
                class="rounded border border-stone-300 px-4 py-2 text-xs font-semibold text-stone-800 disabled:opacity-50"
              >
                {{ 'create.cancel' | translate }}
              </button>
              <button
                type="button"
                [disabled]="submitting()"
                (click)="submitShipment(targetId)"
                class="rounded bg-emerald-800 px-4 py-2 text-xs font-semibold text-white hover:bg-emerald-900 disabled:opacity-50"
              >
                {{ 'invoices.submitShip' | translate }}
              </button>
            </div>
          </div>
        </div>
      }
    </div>
  `
})
export class InvoicesComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(I18nService);

  readonly invoices = signal<InvoiceSummaryDto[]>([]);
  readonly selectedDetail = signal<InvoiceDetailDto | null>(null);
  readonly loading = signal(true);
  readonly shippingInvoiceId = signal<string | null>(null);
  readonly submitting = signal(false);
  readonly carrierError = signal<string | null>(null);
  readonly trackingError = signal<string | null>(null);

  carrier = 'Nova Poshta';
  trackingNumber = '';

  ngOnInit(): void {
    this.loadInvoices();
  }

  openDetails(invoiceId: string): void {
    this.api.getInvoiceById(invoiceId).subscribe({
      next: (detail) => this.selectedDetail.set(detail),
      error: (err: HttpErrorResponse) => this.showApiError(err)
    });
  }

  openShipModal(invoiceId: string): void {
    this.carrierError.set(null);
    this.trackingError.set(null);
    this.shippingInvoiceId.set(invoiceId);
  }

  closeShipModal(): void {
    this.carrierError.set(null);
    this.trackingError.set(null);
    this.shippingInvoiceId.set(null);
  }

  submitShipment(invoiceId: string): void {
    if (this.submitting()) {
      return;
    }

    this.carrierError.set(null);
    this.trackingError.set(null);

    const trimmedCarrier = this.carrier.trim();
    let carrierErr: string | null = null;
    if (trimmedCarrier.length === 0) {
      carrierErr = this.i18n.t('validation.required');
    } else if (trimmedCarrier.length < 2) {
      carrierErr = this.i18n.t('validation.minLength', { min: 2 });
    } else if (trimmedCarrier.length > 100) {
      carrierErr = this.i18n.t('validation.maxLength', { max: 100 });
    }

    const trimmedTracking = this.trackingNumber.trim();
    let trackingErr: string | null = null;
    if (trimmedTracking.length === 0) {
      trackingErr = this.i18n.t('validation.required');
    } else if (trimmedTracking.length < 3) {
      trackingErr = this.i18n.t('validation.minLength', { min: 3 });
    } else if (trimmedTracking.length > 100) {
      trackingErr = this.i18n.t('validation.maxLength', { max: 100 });
    } else if (!TRACKING_NUMBER_REGEX.test(trimmedTracking)) {
      trackingErr = this.i18n.t('validation.trackingFormat');
    }

    this.carrierError.set(carrierErr);
    this.trackingError.set(trackingErr);
    if (carrierErr || trackingErr) {
      return;
    }

    this.submitting.set(true);
    this.api
      .shipInvoice(invoiceId, trimmedCarrier, trimmedTracking)
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: () => {
          this.closeShipModal();
          this.trackingNumber = '';
          this.toast.show(this.i18n.t('toast.shippedSuccess'), 'success');
          this.loadInvoices();
        },
        error: (err: HttpErrorResponse) => this.showApiError(err)
      });
  }

  confirmDelivery(invoiceId: string): void {
    if (this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.api
      .confirmDelivery(invoiceId)
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: () => {
          this.toast.show(this.i18n.t('toast.deliveryConfirmed'), 'success');
          this.auth.refreshProfile().subscribe();
          this.loadInvoices();
        },
        error: (err: HttpErrorResponse) => this.showApiError(err)
      });
  }

  statusClass(status: InvoiceSummaryDto['status']): string {
    switch (status) {
      case 'PaidInEscrow':
      case 'Completed':
        return 'border-emerald-200 bg-emerald-50 text-emerald-800';
      case 'Shipped':
        return 'border-amber-200 bg-amber-50 text-amber-900';
      default:
        return 'border-red-200 bg-red-50 text-red-800';
    }
  }

  private loadInvoices(): void {
    this.api.getInvoices().subscribe({
      next: (list) => {
        this.invoices.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  private showApiError(err: HttpErrorResponse): void {
    const problem = err.error as ApiProblemDetails | undefined;
    this.toast.show(problem?.detail || this.i18n.t('common.errorGeneric'), 'error');
  }
}
