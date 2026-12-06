import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { environment } from '../../../environments/environment';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiProblemDetails, BidHistoryItemDto, LotDetailDto } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuctionSignalRService } from '../../core/services/auction-signalr.service';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';
import { CountdownComponent } from '../../shared/countdown/countdown.component';

@Component({
  selector: 'app-lot-details',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe, CountdownComponent],
  template: `
    <div class="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
      @if (loading()) {
        <div class="py-16 text-center text-sm text-stone-500">{{ 'common.loading' | translate }}</div>
      } @else {
        @if (lot(); as item) {
        <div class="grid gap-8 lg:grid-cols-12">
          <div class="space-y-6 lg:col-span-7">
            <div class="overflow-hidden rounded-lg border border-stone-200 bg-white">
              <div class="aspect-[16/11] bg-stone-100">
                @if (selectedImageUrl()) {
                  <img [src]="imageUrl(selectedImageUrl()!)" [alt]="item.title" class="h-full w-full object-contain" />
                } @else {
                  <div class="flex h-full w-full items-center justify-center text-xs uppercase tracking-widest text-stone-400">
                    {{ categoryName(item) }}
                  </div>
                }
              </div>

              @if (item.images.length > 1) {
                <div class="flex gap-2 border-t border-stone-200 bg-stone-50 p-3">
                  @for (img of item.images; track img.id) {
                    <button
                      type="button"
                      (click)="selectedImageUrl.set(img.url)"
                      class="h-16 w-20 overflow-hidden rounded border"
                      [class]="selectedImageUrl() === img.url ? 'border-emerald-800 ring-1 ring-emerald-800' : 'border-stone-200'"
                    >
                      <img [src]="imageUrl(img.url)" [alt]="item.title" class="h-full w-full object-cover" />
                    </button>
                  }
                </div>
              }
            </div>

            <div class="rounded-lg border border-stone-200 bg-white p-6">
              <div class="mb-3 flex flex-wrap items-center gap-2 text-xs">
                <span class="rounded border border-stone-200 bg-stone-100 px-2.5 py-0.5 font-semibold uppercase tracking-wider text-stone-700">
                  {{ categoryName(item) }}
                </span>
                <span class="rounded border border-stone-200 bg-stone-50 px-2.5 py-0.5 font-medium text-stone-700">
                  {{ 'lot.condition' | translate }}: {{ ('condition.' + item.itemCondition) | translate }}
                </span>
                <span class="rounded border border-stone-200 bg-stone-50 px-2.5 py-0.5 font-mono text-stone-600 tabular-nums">
                  {{ item.viewsCount }} {{ 'lot.viewsCount' | translate }}
                </span>
              </div>

              <h1 class="font-display mb-4 text-3xl font-semibold text-stone-950">{{ item.title }}</h1>

              <h2 class="mb-2 text-xs font-bold uppercase tracking-wider text-stone-600">
                {{ 'lot.description' | translate }}
              </h2>
              <p class="whitespace-pre-line text-sm leading-relaxed text-stone-700">{{ item.description }}</p>

              @if (attributeEntries(item).length > 0) {
                <div class="mt-6 border-t border-stone-100 pt-5">
                  <h2 class="mb-3 text-xs font-bold uppercase tracking-wider text-stone-600">
                    {{ 'lot.specifications' | translate }}
                  </h2>
                  <dl class="grid grid-cols-2 gap-x-6 gap-y-2 text-sm">
                    @for (entry of attributeEntries(item); track entry[0]) {
                      <div class="flex justify-between border-b border-stone-100 py-1.5">
                        <dt class="text-stone-500">{{ entry[0] }}</dt>
                        <dd class="font-medium text-stone-900">{{ entry[1] }}</dd>
                      </div>
                    }
                  </dl>
                </div>
              }
            </div>
          </div>

          <div class="lg:col-span-5">
            <div class="sticky top-20 space-y-5">
              <div class="rounded-lg border border-stone-200 bg-white p-6">
                <div class="mb-4 flex items-center justify-between border-b border-stone-100 pb-3">
                  <div class="flex items-center gap-2">
                    <span
                      class="h-2 w-2 rounded-full"
                      [class]="signalr.connected() ? 'bg-emerald-600' : 'bg-stone-400'"
                    ></span>
                    <span class="font-mono text-xs font-semibold uppercase tracking-wider text-stone-700">
                      {{ item.status === 'Active' ? ('lot.live' | translate) : (('status.' + item.status) | translate) }}
                    </span>
                  </div>
                  <app-countdown [endsAt]="item.endsAt" />
                </div>

                <div class="mb-4 flex items-baseline justify-between">
                  <div>
                    <div class="text-xs uppercase tracking-wider text-stone-500">{{ 'lot.currentBid' | translate }}</div>
                    <div
                      class="font-mono text-3xl font-bold text-stone-950 tabular-nums transition-colors"
                      [class.text-emerald-800]="priceFlash()"
                    >
                      \${{ item.currentPrice | number: '1.2-2' }}
                    </div>
                  </div>
                  <div class="text-right font-mono text-xs text-stone-600 tabular-nums">
                    <div>{{ item.bidsCount }} {{ 'lot.bidsCount' | translate }}</div>
                    <div>{{ 'lot.bidStep' | translate }}: \${{ item.bidStep | number: '1.2-2' }}</div>
                  </div>
                </div>

                <div class="mb-4 flex flex-wrap gap-2">
                  @if (item.softCloseEnabled) {
                    <span class="rounded border border-amber-200 bg-amber-50 px-2.5 py-0.5 text-xs font-medium text-amber-900">
                      {{ 'lot.softClose' | translate }}
                    </span>
                  }
                  <span class="rounded border border-stone-200 bg-stone-50 px-2.5 py-0.5 text-xs font-medium text-stone-700">
                    @if (!item.hasReservePrice) {
                      {{ 'lot.noReserve' | translate }}
                    } @else if (item.reserveMet) {
                      {{ 'lot.reserveMet' | translate }}
                    } @else {
                      {{ 'lot.reserveNotMet' | translate }}
                    }
                  </span>
                </div>

                @if (conflictBanner()) {
                  <div class="mb-4 rounded border border-red-200 bg-red-50 px-3 py-2 text-xs font-medium text-red-800">
                    {{ conflictBanner() }}
                  </div>
                }
                @if (errorMessage()) {
                  <div class="mb-4 rounded border border-red-200 bg-red-50 px-3 py-2 text-xs font-medium text-red-800">
                    {{ errorMessage() }}
                  </div>
                }

                @if (item.status === 'Active') {
                  @if (!auth.isAuthenticated()) {
                    <a
                      routerLink="/login"
                      [queryParams]="{ returnUrl: '/lots/' + item.id }"
                      class="block w-full rounded bg-emerald-800 px-4 py-2.5 text-center text-sm font-semibold text-white hover:bg-emerald-900"
                    >
                      {{ 'lot.signInToBid' | translate }}
                    </a>
                  } @else if (isSeller(item)) {
                    <div class="rounded border border-stone-200 bg-stone-100 px-4 py-3 text-center text-xs font-medium text-stone-700">
                      {{ 'lot.ownLotNotice' | translate }}
                    </div>
                  } @else {
                    <div class="space-y-4">
                      <div>
                        <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
                          {{ 'lot.yourBid' | translate }}
                        </label>
                        <div class="flex gap-2">
                          <input
                            type="number"
                            [(ngModel)]="manualBidAmount"
                            class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
                          />
                          <button
                            type="button"
                            [disabled]="submitting()"
                            (click)="submitManualBid()"
                            class="shrink-0 rounded bg-emerald-800 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-900 disabled:opacity-50"
                          >
                            {{ 'lot.placeBid' | translate }}
                          </button>
                        </div>
                        <p class="mt-1 font-mono text-xs text-stone-500 tabular-nums">
                          {{ 'lot.minNext' | translate: { amount: '$' + item.minNextBid.toFixed(2) } }}
                        </p>
                      </div>

                      @if (item.buyNowPrice && item.currentPrice < item.buyNowPrice) {
                        <button
                          type="button"
                          [disabled]="submitting()"
                          (click)="executeBuyNow()"
                          class="w-full rounded border border-stone-950 bg-stone-950 px-4 py-2.5 text-sm font-semibold text-white hover:bg-stone-800 disabled:opacity-50"
                        >
                          {{ 'lot.buyNow' | translate: { amount: '$' + item.buyNowPrice.toFixed(2) } }}
                        </button>
                      }

                      <div class="border-t border-stone-100 pt-4">
                        <h3 class="text-xs font-bold uppercase tracking-wider text-stone-700">
                          {{ 'lot.proxyTitle' | translate }}
                        </h3>
                        <p class="mt-1 text-xs text-stone-500">{{ 'lot.proxyHint' | translate }}</p>
                        <div class="mt-2 flex gap-2">
                          <input
                            type="number"
                            [(ngModel)]="proxyMaxAmount"
                            [placeholder]="'lot.proxyMax' | translate"
                            class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
                          />
                          <button
                            type="button"
                            [disabled]="submitting()"
                            (click)="submitProxyBid()"
                            class="shrink-0 rounded border border-stone-300 bg-white px-3.5 py-2 text-xs font-semibold text-stone-900 hover:bg-stone-100 disabled:opacity-50"
                          >
                            {{ 'lot.setProxy' | translate }}
                          </button>
                        </div>
                      </div>
                    </div>
                  }
                }
              </div>

              <div class="rounded-lg border border-stone-200 bg-white p-5">
                <h2 class="mb-3 text-xs font-bold uppercase tracking-wider text-stone-700">
                  {{ 'lot.recentBids' | translate }}
                </h2>
                @if (bids().length === 0) {
                  <p class="text-xs text-stone-500">{{ 'lot.noBids' | translate }}</p>
                } @else {
                  <div class="overflow-x-auto">
                    <table class="w-full text-left text-xs">
                      <thead class="border-b border-stone-200 text-stone-500">
                        <tr>
                          <th class="pb-2 font-semibold">{{ 'lot.bidder' | translate }}</th>
                          <th class="pb-2 font-semibold">{{ 'lot.amount' | translate }}</th>
                          <th class="pb-2 font-semibold">{{ 'lot.type' | translate }}</th>
                          <th class="pb-2 text-right font-semibold">{{ 'lot.time' | translate }}</th>
                        </tr>
                      </thead>
                      <tbody class="divide-y divide-stone-100">
                        @for (b of bids(); track b.id) {
                          <tr>
                            <td class="py-2 font-mono text-stone-700">{{ b.maskedBidder }}</td>
                            <td class="py-2 font-mono font-semibold text-stone-950 tabular-nums">
                              \${{ b.amount | number: '1.2-2' }}
                            </td>
                            <td class="py-2">
                              <span
                                class="rounded px-1.5 py-0.5 text-[10px] font-semibold"
                                [class]="b.isAutoBid ? 'bg-stone-100 text-stone-700' : 'bg-emerald-50 text-emerald-800'"
                              >
                                {{ (b.isAutoBid ? 'lot.auto' : 'lot.manual') | translate }}
                              </span>
                            </td>
                            <td class="py-2 text-right font-mono text-stone-500 tabular-nums">
                              {{ b.createdAt | date: 'shortTime' }}
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                }
              </div>
            </div>
          </div>
        </div>
        }
      }
    </div>
  `
})
export class LotDetailsComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  private readonly destroy$ = new Subject<void>();
  readonly auth = inject(AuthService);
  readonly i18n = inject(I18nService);
  readonly signalr = inject(AuctionSignalRService);

  readonly lot = signal<LotDetailDto | null>(null);
  readonly bids = signal<BidHistoryItemDto[]>([]);
  readonly selectedImageUrl = signal<string | null>(null);
  readonly loading = signal(true);
  readonly submitting = signal(false);
  readonly priceFlash = signal(false);
  readonly conflictBanner = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);

  manualBidAmount = 0;
  proxyMaxAmount = 0;
  private lotId = '';

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntil(this.destroy$)).subscribe((params) => {
      const nextId = params.get('id') ?? '';
      if (this.lotId && this.lotId !== nextId) {
        void this.signalr.leaveLot(this.lotId);
      }
      this.lotId = nextId;
      this.selectedImageUrl.set(null);
      this.loading.set(true);
      this.loadLot(true);
      this.loadHistory();
      void this.signalr.joinLot(this.lotId, () => {
        this.loadLot(false);
        this.loadHistory();
      });
    });

    this.signalr.bidPlaced$.pipe(takeUntil(this.destroy$)).subscribe((evt) => {
      if (evt.lotId !== this.lotId) return;
      this.lot.update((curr) =>
        curr
          ? {
              ...curr,
              currentPrice: evt.currentPrice,
              minNextBid: evt.minNextBid,
              bidsCount: evt.bidsCount,
              endsAt: evt.endsAt
            }
          : curr
      );
      this.manualBidAmount = evt.minNextBid;
      this.triggerPriceFlash();
      this.loadHistory();
    });

    this.signalr.auctionExtended$.pipe(takeUntil(this.destroy$)).subscribe((evt) => {
      if (evt.lotId !== this.lotId) return;
      this.lot.update((curr) => (curr ? { ...curr, endsAt: evt.newEndsAt } : curr));
      this.toast.show(this.i18n.t('toast.auctionExtended'), 'warning');
    });

    this.signalr.auctionEnded$.pipe(takeUntil(this.destroy$)).subscribe((evt) => {
      if (evt.lotId !== this.lotId) return;
      this.loadLot(false);
    });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    if (this.lotId) {
      void this.signalr.leaveLot(this.lotId);
    }
  }

  submitManualBid(): void {
    if (this.submitting()) return;
    this.submitting.set(true);
    this.conflictBanner.set(null);
    this.errorMessage.set(null);

    this.api.placeBid(this.lotId, this.manualBidAmount).subscribe({
      next: () => {
        this.toast.show(this.i18n.t('toast.bidPlaced'), 'success');
        this.auth.refreshProfile().subscribe();
        this.loadLot(false);
        this.loadHistory();
        this.submitting.set(false);
      },
      error: (err: HttpErrorResponse) => this.handleBidError(err)
    });
  }

  submitProxyBid(): void {
    if (this.submitting()) return;
    this.submitting.set(true);
    this.conflictBanner.set(null);
    this.errorMessage.set(null);

    this.api.placeProxyBid(this.lotId, this.proxyMaxAmount).subscribe({
      next: () => {
        this.toast.show(this.i18n.t('toast.proxySet'), 'success');
        this.auth.refreshProfile().subscribe();
        this.loadLot(false);
        this.loadHistory();
        this.submitting.set(false);
      },
      error: (err: HttpErrorResponse) => this.handleBidError(err)
    });
  }

  executeBuyNow(): void {
    if (this.submitting()) return;
    this.submitting.set(true);
    this.errorMessage.set(null);

    this.api.buyNow(this.lotId).subscribe({
      next: (res) => {
        this.auth.refreshProfile().subscribe();
        this.submitting.set(false);
        if (res.invoiceId) {
          void this.router.navigate(['/invoices', res.invoiceId, 'pay']);
        } else {
          this.loadLot(false);
        }
      },
      error: (err: HttpErrorResponse) => this.handleBidError(err)
    });
  }

  categoryName(item: LotDetailDto): string {
    return this.i18n.lang() === 'uk' ? item.categoryNameUk : item.categoryNameEn;
  }

  attributeEntries(item: LotDetailDto): [string, string][] {
    return Object.entries(item.attributes ?? {});
  }

  isSeller(item: LotDetailDto): boolean {
    return this.auth.profile()?.id === item.sellerId;
  }

  imageUrl(path: string): string {
    return path.startsWith('http') ? path : `${environment.uploadsBaseUrl}${path}`;
  }

  private loadLot(trackView: boolean): void {
    this.api.getLotById(this.lotId, trackView).subscribe({
      next: (data) => {
        this.lot.set(data);
        if (!this.selectedImageUrl() && data.images.length > 0) {
          this.selectedImageUrl.set(data.images[0].url);
        }
        this.manualBidAmount = data.minNextBid;
        if (this.proxyMaxAmount < data.minNextBid) {
          this.proxyMaxAmount = data.minNextBid + data.bidStep;
        }
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  private loadHistory(): void {
    this.api.getBidHistory(this.lotId).subscribe((items) => this.bids.set(items));
  }

  private handleBidError(err: HttpErrorResponse): void {
    const problem = err.error as ApiProblemDetails | undefined;
    if (err.status === 409) {
      const price = problem?.currentPrice ?? this.lot()?.currentPrice ?? 0;
      this.conflictBanner.set(this.i18n.t('lot.conflictBanner', { price: `$${price.toFixed(2)}` }));
      this.loadLot(false);
      this.loadHistory();
    } else {
      this.errorMessage.set(problem?.detail || this.i18n.t('common.errorGeneric'));
    }
    this.submitting.set(false);
  }

  private triggerPriceFlash(): void {
    this.priceFlash.set(true);
    setTimeout(() => this.priceFlash.set(false), 1000);
  }
}
