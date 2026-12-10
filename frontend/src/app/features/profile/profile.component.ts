import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import {
  ActiveBidSummaryDto,
  ApiProblemDetails,
  LotSummaryDto,
  WalletTransactionDto
} from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';

const OPTIONAL_PHONE_REGEX = /^\+?[0-9\s\-()]{7,30}$/;
const MAX_DEPOSIT_AMOUNT = 1_000_000;

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe],
  template: `
    <div class="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div class="mb-6 flex flex-wrap items-center justify-between gap-4 border-b border-[#E5E0D8] pb-4">
        <h1 class="font-display text-3xl font-medium text-[#171614]">
          {{ 'profile.title' | translate }}
        </h1>
        <a routerLink="/lots/create" class="rounded-sm bg-[#14532D] px-4 py-2 text-xs font-semibold text-white transition-colors hover:bg-[#0F3D21]">
          {{ 'nav.createLot' | translate }}
        </a>
      </div>

      <div class="grid gap-8 lg:grid-cols-12">
        <aside class="lg:col-span-3">
          <div class="space-y-1 rounded-sm border border-[#E5E0D8] bg-white p-2 text-sm font-medium">
            <button
              type="button"
              (click)="activeTab.set('overview')"
              class="block w-full rounded-sm px-3 py-2 text-left"
              [class]="activeTab() === 'overview' ? 'bg-[#171614] text-white' : 'text-[#6B655D] hover:bg-[#F7F5F0] hover:text-[#171614]'"
            >
              {{ 'profile.tabOverview' | translate }}
            </button>
            <button
              type="button"
              (click)="activeTab.set('bids')"
              class="block w-full rounded-sm px-3 py-2 text-left"
              [class]="activeTab() === 'bids' ? 'bg-[#171614] text-white' : 'text-[#6B655D] hover:bg-[#F7F5F0] hover:text-[#171614]'"
            >
              {{ 'profile.tabBids' | translate }}
            </button>
            <button
              type="button"
              (click)="activeTab.set('lots')"
              class="block w-full rounded-sm px-3 py-2 text-left"
              [class]="activeTab() === 'lots' ? 'bg-[#171614] text-white' : 'text-[#6B655D] hover:bg-[#F7F5F0] hover:text-[#171614]'"
            >
              {{ 'profile.tabLots' | translate }}
            </button>
            <a
              routerLink="/profile/invoices"
              class="block w-full rounded-sm px-3 py-2 text-left text-[#6B655D] hover:bg-[#F7F5F0] hover:text-[#171614]"
            >
              {{ 'profile.tabInvoices' | translate }} →
            </a>
          </div>
        </aside>

        <main class="space-y-6 lg:col-span-9">
          @if (activeTab() === 'overview') {
            @if (auth.profile(); as user) {
              <div class="grid gap-6 md:grid-cols-2">
                <div class="rounded-lg border border-stone-200 bg-white p-6">
                  <h2 class="mb-4 text-xs font-bold uppercase tracking-wider text-stone-700">
                    {{ 'profile.wallet' | translate }}
                  </h2>
                  <div class="grid grid-cols-2 gap-4 border-b border-stone-100 pb-4">
                    <div>
                      <div class="text-xs text-stone-500">{{ 'profile.availableBalance' | translate }}</div>
                      <div class="font-mono text-2xl font-bold text-emerald-800 tabular-nums">
                        \${{ user.balance | number: '1.2-2' }}
                      </div>
                    </div>
                    <div>
                      <div class="text-xs text-stone-500">{{ 'profile.heldBalance' | translate }}</div>
                      <div class="font-mono text-2xl font-bold text-stone-800 tabular-nums">
                        \${{ user.heldBalance | number: '1.2-2' }}
                      </div>
                    </div>
                  </div>
                  <div class="mt-4 flex gap-2">
                    <input
                      type="number"
                      [(ngModel)]="depositAmount"
                      (ngModelChange)="depositError.set(null)"
                      [placeholder]="'profile.depositAmount' | translate"
                      class="w-full rounded border border-stone-300 px-3 py-1.5 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
                    />
                    <button
                      type="button"
                      (click)="deposit()"
                      class="shrink-0 rounded-sm bg-[#14532D] px-4 py-1.5 text-xs font-semibold text-white transition-colors hover:bg-[#0F3D21]"
                    >
                      {{ 'profile.confirmDeposit' | translate }}
                    </button>
                  </div>
                  @if (depositError(); as err) {
                    <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ err }}</p>
                  }
                </div>

                <div class="rounded-lg border border-stone-200 bg-white p-6">
                  <h2 class="mb-4 text-xs font-bold uppercase tracking-wider text-stone-700">
                    {{ 'profile.details' | translate }}
                  </h2>
                  <div class="space-y-3">
                    <div>
                      <label class="mb-1 block text-xs text-stone-500">{{ 'auth.fullName' | translate }}</label>
                      <input
                        type="text"
                        [(ngModel)]="fullName"
                        (ngModelChange)="fullNameError.set(null)"
                        class="w-full rounded border border-stone-300 px-3 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
                      />
                      @if (fullNameError(); as err) {
                        <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ err }}</p>
                      }
                    </div>
                    <div>
                      <label class="mb-1 block text-xs text-stone-500">{{ 'auth.phone' | translate }}</label>
                      <input
                        type="text"
                        [(ngModel)]="phone"
                        (ngModelChange)="phoneError.set(null)"
                        class="w-full rounded border border-stone-300 px-3 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
                      />
                      @if (phoneError(); as err) {
                        <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ err }}</p>
                      }
                    </div>
                    <button
                      type="button"
                      (click)="saveProfile()"
                      class="rounded bg-stone-950 px-4 py-1.5 text-xs font-semibold text-white hover:bg-stone-800"
                    >
                      {{ 'profile.save' | translate }}
                    </button>
                  </div>
                </div>
              </div>

              <div class="rounded-lg border border-stone-200 bg-white p-6">
                <h2 class="mb-4 text-xs font-bold uppercase tracking-wider text-stone-700">
                  {{ 'profile.changePassword' | translate }}
                </h2>
                <div class="grid gap-3 sm:grid-cols-3 sm:items-start">
                  <div>
                    <label class="mb-1 block text-xs text-stone-500">{{ 'profile.currentPassword' | translate }}</label>
                    <input
                      type="password"
                      [(ngModel)]="currentPassword"
                      (ngModelChange)="currentPasswordError.set(null)"
                      class="w-full rounded border border-stone-300 px-3 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
                    />
                    @if (currentPasswordError(); as err) {
                      <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ err }}</p>
                    }
                  </div>
                  <div>
                    <label class="mb-1 block text-xs text-stone-500">{{ 'profile.newPassword' | translate }}</label>
                    <input
                      type="password"
                      [(ngModel)]="newPassword"
                      (ngModelChange)="newPasswordError.set(null)"
                      class="w-full rounded border border-stone-300 px-3 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
                    />
                    @if (newPasswordError(); as err) {
                      <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ err }}</p>
                    }
                  </div>
                  <div>
                    <label class="mb-1 block text-xs text-stone-500">{{ 'auth.confirmPassword' | translate }}</label>
                    <input
                      type="password"
                      [(ngModel)]="confirmNewPassword"
                      (ngModelChange)="confirmNewPasswordError.set(null)"
                      class="w-full rounded border border-stone-300 px-3 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
                    />
                    @if (confirmNewPasswordError(); as err) {
                      <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ err }}</p>
                    }
                  </div>
                </div>
                <div class="mt-3">
                  <button
                    type="button"
                    (click)="changePassword()"
                    class="rounded border border-stone-300 bg-white px-4 py-1.5 text-xs font-semibold text-stone-900 hover:bg-stone-100"
                  >
                    {{ 'profile.updatePassword' | translate }}
                  </button>
                </div>
              </div>
            }

            <div class="rounded-lg border border-stone-200 bg-white p-6">
              <h2 class="mb-4 text-xs font-bold uppercase tracking-wider text-stone-700">
                {{ 'profile.transactions' | translate }}
              </h2>
              <div class="overflow-x-auto">
                <table class="w-full text-left text-xs">
                  <thead class="border-b border-stone-200 text-stone-500">
                    <tr>
                      <th class="pb-2 font-semibold">{{ 'lot.type' | translate }}</th>
                      <th class="pb-2 font-semibold">{{ 'lot.amount' | translate }}</th>
                      <th class="pb-2 font-semibold">{{ 'lot.time' | translate }}</th>
                    </tr>
                  </thead>
                  <tbody class="divide-y divide-stone-100">
                    @for (tx of transactions(); track tx.id) {
                      <tr>
                        <td class="py-2 font-medium text-stone-800">
                          {{ ('txType.' + tx.type) | translate }} — {{ tx.description }}
                        </td>
                        <td class="py-2 font-mono font-semibold tabular-nums">\${{ tx.amount | number: '1.2-2' }}</td>
                        <td class="py-2 font-mono text-stone-500">{{ tx.createdAt | date: 'short' }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            </div>
          }

          @if (activeTab() === 'bids') {
            <div class="rounded-lg border border-stone-200 bg-white p-6">
              <h2 class="mb-4 text-xs font-bold uppercase tracking-wider text-stone-700">
                {{ 'profile.tabBids' | translate }}
              </h2>
              @if (activeBids().length === 0) {
                <p class="text-sm text-stone-500">{{ 'profile.noActiveBids' | translate }}</p>
              } @else {
                <div class="overflow-x-auto">
                  <table class="w-full text-left text-sm">
                    <thead class="border-b border-stone-200 text-xs text-stone-500">
                      <tr>
                        <th class="pb-2 font-semibold">{{ 'invoices.lot' | translate }}</th>
                        <th class="pb-2 font-semibold">{{ 'profile.myHighest' | translate }}</th>
                        <th class="pb-2 font-semibold">{{ 'profile.myProxy' | translate }}</th>
                        <th class="pb-2 font-semibold">{{ 'lot.currentBid' | translate }}</th>
                        <th class="pb-2 font-semibold">{{ 'catalog.status' | translate }}</th>
                        <th class="pb-2 font-semibold"></th>
                      </tr>
                    </thead>
                    <tbody class="divide-y divide-stone-100">
                      @for (bid of activeBids(); track bid.lotId) {
                        <tr>
                          <td class="py-3 font-medium text-stone-900">{{ bid.lotTitle }}</td>
                          <td class="py-3 font-mono tabular-nums">\${{ bid.myHighestBid | number: '1.2-2' }}</td>
                          <td class="py-3 font-mono text-stone-600 tabular-nums">
                            {{ bid.myProxyMax != null ? ('$' + (bid.myProxyMax | number: '1.2-2')) : '—' }}
                          </td>
                          <td class="py-3 font-mono font-semibold tabular-nums">\${{ bid.currentPrice | number: '1.2-2' }}</td>
                          <td class="py-3">
                            <span
                              class="inline-block whitespace-nowrap rounded border px-2 py-0.5 text-xs font-semibold"
                              [class]="bid.status === 'Winning'
                                ? 'border-emerald-200 bg-emerald-50 text-emerald-800'
                                : 'border-red-200 bg-red-50 text-red-800'"
                            >
                              {{ ('status.' + bid.status) | translate }}
                            </span>
                          </td>
                          <td class="py-3 text-right">
                            <a [routerLink]="['/lots', bid.lotId]" class="text-xs font-semibold text-emerald-800 hover:underline">
                              {{ 'profile.continueBid' | translate }}
                            </a>
                          </td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              }
            </div>
          }

          @if (activeTab() === 'lots') {
            <div class="rounded-lg border border-stone-200 bg-white p-6">
              <h2 class="mb-4 text-xs font-bold uppercase tracking-wider text-stone-700">
                {{ 'profile.tabLots' | translate }}
              </h2>
              @if (sellerLots().length === 0) {
                <p class="text-sm text-stone-500">{{ 'profile.noSellerLots' | translate }}</p>
              } @else {
                <div class="overflow-x-auto">
                  <table class="w-full text-left text-sm">
                    <thead class="border-b border-stone-200 text-xs text-stone-500">
                      <tr>
                        <th class="pb-2 font-semibold">{{ 'invoices.lot' | translate }}</th>
                        <th class="pb-2 font-semibold">{{ 'lot.currentBid' | translate }}</th>
                        <th class="pb-2 font-semibold">{{ 'lot.bidsCount' | translate }}</th>
                        <th class="pb-2 font-semibold">{{ 'catalog.status' | translate }}</th>
                        <th class="pb-2 text-right font-semibold">{{ 'invoices.actions' | translate }}</th>
                      </tr>
                    </thead>
                    <tbody class="divide-y divide-stone-100">
                      @for (lot of sellerLots(); track lot.id) {
                        <tr>
                          <td class="py-3">
                            <a [routerLink]="['/lots', lot.id]" class="font-medium text-stone-900 hover:text-emerald-800">
                              {{ lot.title }}
                            </a>
                          </td>
                          <td class="py-3 font-mono font-semibold tabular-nums">\${{ lot.currentPrice | number: '1.2-2' }}</td>
                          <td class="py-3 font-mono tabular-nums">{{ lot.bidsCount }}</td>
                          <td class="py-3 font-mono text-xs">{{ ('status.' + lot.status) | translate }}</td>
                          <td class="py-3 text-right">
                            @if (canModifyLot(lot)) {
                              <div class="inline-flex items-center gap-2">
                                <a
                                  [routerLink]="['/lots', lot.id, 'edit']"
                                  class="rounded border border-stone-300 px-2.5 py-1 text-xs font-semibold text-stone-800 hover:bg-stone-100"
                                >
                                  {{ 'profile.editLot' | translate }}
                                </a>
                                <button
                                  type="button"
                                  (click)="cancelLot(lot.id)"
                                  class="rounded border border-red-200 bg-red-50 px-2.5 py-1 text-xs font-semibold text-red-800 hover:bg-red-100"
                                >
                                  {{ 'profile.cancelLot' | translate }}
                                </button>
                              </div>
                            }
                          </td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              }
            </div>
          }
        </main>
      </div>
    </div>
  `
})
export class ProfileComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(I18nService);
  readonly auth = inject(AuthService);

  readonly activeTab = signal<'overview' | 'bids' | 'lots'>('overview');
  readonly transactions = signal<WalletTransactionDto[]>([]);
  readonly activeBids = signal<ActiveBidSummaryDto[]>([]);
  readonly sellerLots = signal<LotSummaryDto[]>([]);
  readonly depositError = signal<string | null>(null);
  readonly fullNameError = signal<string | null>(null);
  readonly phoneError = signal<string | null>(null);
  readonly currentPasswordError = signal<string | null>(null);
  readonly newPasswordError = signal<string | null>(null);
  readonly confirmNewPasswordError = signal<string | null>(null);

  fullName = '';
  phone = '';
  depositAmount: number | string | null = 500;
  currentPassword = '';
  newPassword = '';
  confirmNewPassword = '';

  ngOnInit(): void {
    this.auth.refreshProfile().subscribe((p) => {
      this.fullName = p.fullName;
      this.phone = p.phone ?? '';
    });
    this.loadTransactions();
    this.api.getActiveBids().subscribe((items) => this.activeBids.set(items));
    this.loadSellerLots();
  }

  deposit(): void {
    this.depositError.set(null);

    if (
      this.depositAmount === null ||
      this.depositAmount === undefined ||
      String(this.depositAmount).trim().length === 0
    ) {
      this.depositError.set(this.i18n.t('validation.required'));
      return;
    }

    const raw = String(this.depositAmount).trim();
    const amount = Number(raw);
    if (!Number.isFinite(amount) || amount <= 0) {
      this.depositError.set(this.i18n.t('validation.positiveAmount'));
      return;
    }

    if (amount > MAX_DEPOSIT_AMOUNT) {
      this.depositError.set(this.i18n.t('validation.max', { max: MAX_DEPOSIT_AMOUNT }));
      return;
    }

    if (!this.hasAtMostDecimalPlaces(raw, amount, 2)) {
      this.depositError.set(this.i18n.t('validation.maxDecimalPlaces', { max: 2 }));
      return;
    }

    this.api.depositFunds(amount).subscribe({
      next: () => {
        this.auth.refreshProfile().subscribe();
        this.loadTransactions();
        this.toast.show(`+$${amount.toFixed(2)}`, 'success');
      },
      error: (err) => this.showApiError(err)
    });
  }

  saveProfile(): void {
    this.fullNameError.set(null);
    this.phoneError.set(null);

    const trimmedName = this.fullName.trim();
    let nameErr: string | null = null;
    if (trimmedName.length === 0) {
      nameErr = this.i18n.t('validation.required');
    } else if (trimmedName.length < 2) {
      nameErr = this.i18n.t('validation.minLength', { min: 2 });
    } else if (trimmedName.length > 150) {
      nameErr = this.i18n.t('validation.maxLength', { max: 150 });
    }

    const trimmedPhone = this.phone.trim();
    let phoneErr: string | null = null;
    if (trimmedPhone.length > 0) {
      if (trimmedPhone.length > 30) {
        phoneErr = this.i18n.t('validation.maxLength', { max: 30 });
      } else if (!OPTIONAL_PHONE_REGEX.test(trimmedPhone)) {
        phoneErr = this.i18n.t('validation.phone');
      }
    }

    this.fullNameError.set(nameErr);
    this.phoneError.set(phoneErr);
    if (nameErr || phoneErr) {
      return;
    }

    this.api.updateProfile(trimmedName, trimmedPhone || null).subscribe({
      next: () => {
        this.auth.refreshProfile().subscribe();
        this.toast.show(this.i18n.t('toast.profileUpdated'), 'success');
      },
      error: (err) => this.showApiError(err)
    });
  }

  changePassword(): void {
    this.currentPasswordError.set(null);
    this.newPasswordError.set(null);
    this.confirmNewPasswordError.set(null);

    let currentErr: string | null = null;
    if (!this.currentPassword) {
      currentErr = this.i18n.t('validation.required');
    }

    let newErr: string | null = null;
    if (!this.newPassword) {
      newErr = this.i18n.t('validation.required');
    } else if (this.newPassword.length < 8) {
      newErr = this.i18n.t('validation.minLength', { min: 8 });
    } else if (this.newPassword.length > 128) {
      newErr = this.i18n.t('validation.maxLength', { max: 128 });
    } else if (
      !/[A-Z]/.test(this.newPassword) ||
      !/[a-z]/.test(this.newPassword) ||
      !/[0-9]/.test(this.newPassword)
    ) {
      newErr = this.i18n.t('validation.passwordComplexity');
    } else if (this.currentPassword && this.newPassword === this.currentPassword) {
      newErr = this.i18n.t('validation.newPasswordMustDiffer');
    }

    let confirmErr: string | null = null;
    if (!this.confirmNewPassword) {
      confirmErr = this.i18n.t('validation.required');
    } else if (this.newPassword !== this.confirmNewPassword) {
      confirmErr = this.i18n.t('validation.passwordMismatch');
    }

    this.currentPasswordError.set(currentErr);
    this.newPasswordError.set(newErr);
    this.confirmNewPasswordError.set(confirmErr);
    if (currentErr || newErr || confirmErr) {
      return;
    }

    this.api.changePassword(this.currentPassword, this.newPassword).subscribe({
      next: () => {
        this.currentPassword = '';
        this.newPassword = '';
        this.confirmNewPassword = '';
        this.toast.show(this.i18n.t('toast.passwordUpdated'), 'success');
      },
      error: (err) => this.showApiError(err)
    });
  }

  private hasAtMostDecimalPlaces(raw: string, num: number, maxScale: number): boolean {
    if (/^-?\d+(\.\d+)?$/.test(raw)) {
      const fractional = raw.split('.')[1];
      return !fractional || fractional.length <= maxScale;
    }
    const rounded = Number(num.toFixed(maxScale));
    return Math.abs(num - rounded) <= 1e-12;
  }

  canModifyLot(lot: LotSummaryDto): boolean {
    return lot.status === 'Scheduled' || (lot.status === 'Active' && lot.bidsCount === 0);
  }

  cancelLot(lotId: string): void {
    this.api.deleteLot(lotId).subscribe({
      next: () => {
        this.toast.show(this.i18n.t('toast.lotCancelled'), 'success');
        this.loadSellerLots();
      },
      error: (err) => this.showApiError(err)
    });
  }

  private loadTransactions(): void {
    this.api.getWalletTransactions().subscribe((res) => this.transactions.set(res.items));
  }

  private loadSellerLots(): void {
    this.api.getSellerLots().subscribe((res) => this.sellerLots.set(res.items));
  }

  private showApiError(err: HttpErrorResponse): void {
    const problem = err.error as ApiProblemDetails | undefined;
    this.toast.show(problem?.detail || this.i18n.t('common.errorGeneric'), 'error');
  }
}
