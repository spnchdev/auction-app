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
    <div class="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      @if (loading()) {
        <div class="py-16 text-center text-sm text-[#6B655D]">{{ 'common.loading' | translate }}</div>
      } @else {
        @if (lot(); as item) {
          <div class="grid gap-10 lg:grid-cols-12">
            <div class="space-y-8 lg:col-span-7">
              <div>
                <div class="aspect-[4/3] overflow-hidden bg-[#ECE8E0]">
                  @if (selectedImageUrl()) {
                    <img [src]="imageUrl(selectedImageUrl()!)" [alt]="item.title" class="h-full w-full object-contain" />
                  } @else {
                    <div class="flex h-full w-full items-center justify-center font-mono text-xs uppercase tracking-[0.2em] text-[#6B655D]">
                      {{ categoryName(item) }}
                    </div>
                  }
                </div>

                @if (item.images.length > 1) {
                  <div class="mt-3 flex gap-2.5">
                    @for (img of item.images; track img.id) {
                      <button
                        type="button"
                        (click)="selectedImageUrl.set(img.url)"
                        class="h-16 w-20 overflow-hidden border transition-colors"
                        [class]="selectedImageUrl() === img.url ? 'border-[#171614]' : 'border-[#E5E0D8] opacity-75 hover:opacity-100'"
                      >
                        <img [src]="imageUrl(img.url)" [alt]="item.title" class="h-full w-full object-cover" />
                      </button>
                    }
                  </div>
                }
              </div>

              <div class="border-t border-[#E5E0D8] pt-6">
                <div class="mb-3 flex flex-wrap items-center gap-3 font-mono text-xs uppercase tracking-wider text-[#6B655D]">
                  <span>{{ categoryName(item) }}</span>
                  <span>·</span>
                  <span>{{ 'lot.condition' | translate }}: {{ ('condition.' + item.itemCondition) | translate }}</span>
                  <span>·</span>
                  <span class="tabular-nums">{{ item.viewsCount }} {{ 'lot.viewsCount' | translate }}</span>
                </div>

                <h1 class="font-display mb-5 text-3xl font-medium leading-tight text-[#171614] sm:text-4xl">
                  {{ item.title }}
                </h1>

                <h2 class="mb-2 font-mono text-[11px] font-semibold uppercase tracking-[0.16em] text-[#6B655D]">
                  {{ 'lot.description' | translate }}
                </h2>
                <p class="whitespace-pre-line text-sm leading-relaxed text-[#2C2A27]">{{ item.description }}</p>

                @if (attributeEntries(item).length > 0) {
                  <div class="mt-8 border-t border-[#E5E0D8] pt-6">
                    <h2 class="mb-3 font-mono text-[11px] font-semibold uppercase tracking-[0.16em] text-[#6B655D]">
                      {{ 'lot.specifications' | translate }}
                    </h2>
                    <dl class="grid grid-cols-1 gap-x-8 text-sm sm:grid-cols-2">
                      @for (entry of attributeEntries(item); track entry[0]) {
                        <div class="flex justify-between border-b border-[#E5E0D8] py-2">
                          <dt class="text-[#6B655D]">{{ entry[0] }}</dt>
                          <dd class="font-medium text-[#171614]">{{ entry[1] }}</dd>
                        </div>
                      }
                    </dl>
                  </div>
                }
              </div>
            </div>

            <div class="lg:col-span-5">
              <div class="sticky top-20 space-y-6">
                <div class="rounded-sm border border-[#E5E0D8] bg-white p-6">
                  <div class="mb-5 flex items-center justify-between border-b border-[#E5E0D8] pb-3.5">
                    <div class="flex items-center gap-2">
                      <span
                        class="h-2 w-2 rounded-full"
                        [class]="signalr.connected() ? 'bg-[#14532D]' : 'bg-[#C8C1B6]'"
                      ></span>
                      <span class="font-mono text-xs font-semibold uppercase tracking-wider text-[#171614]">
                        {{ item.status === 'Active' ? ('lot.live' | translate) : (('status.' + item.status) | translate) }}
                      </span>
                    </div>
                    <app-countdown [endsAt]="item.endsAt" />
                  </div>

                  <div class="mb-5 flex items-baseline justify-between">
                    <div>
                      <div class="font-mono text-[11px] uppercase tracking-wider text-[#6B655D]">
                        {{ 'lot.currentBid' | translate }}
                      </div>
                      <div
                        class="font-mono text-3xl font-semibold text-[#171614] tabular-nums transition-colors duration-300"
                        [class.text-[#14532D]]="priceFlash()"
                      >
                        \${{ item.currentPrice | number: '1.2-2' }}
                      </div>
                    </div>
                    <div class="text-right font-mono text-xs text-[#6B655D] tabular-nums">
                      <div>{{ item.bidsCount }} {{ 'lot.bidsCount' | translate }}</div>
                      <div>{{ 'lot.bidStep' | translate }}: \${{ item.bidStep | number: '1.2-2' }}</div>
                    </div>
                  </div>

                  <div class="mb-5 flex flex-wrap gap-4 border-y border-[#E5E0D8] py-2.5 font-mono text-[11px] text-[#6B655D]">
                    @if (item.softCloseEnabled) {
                      <span>{{ 'lot.softClose' | translate }}</span>
                    }
                    <span>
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
                    <div class="mb-4 rounded-sm border border-[#9A3412]/30 bg-[#FEF2F2] px-3 py-2 text-xs font-medium text-[#9A3412]">
                      {{ conflictBanner() }}
                    </div>
                  }
                  @if (errorMessage()) {
                    <div class="mb-4 rounded-sm border border-[#9A3412]/30 bg-[#FEF2F2] px-3 py-2 text-xs font-medium text-[#9A3412]">
                      {{ errorMessage() }}
                    </div>
                  }

                  @if (item.status === 'Active') {
                    @if (!auth.isAuthenticated()) {
                      <a
                        routerLink="/login"
                        [queryParams]="{ returnUrl: '/lots/' + item.id }"
                        class="block w-full rounded-sm bg-[#14532D] px-4 py-2.5 text-center text-sm font-semibold text-white transition-colors hover:bg-[#0F3D21]"
                      >
                        {{ 'lot.signInToBid' | translate }}
                      </a>
                    } @else if (isSeller(item)) {
                      <div class="rounded-sm border border-[#E5E0D8] bg-[#F7F5F0] px-4 py-3 text-center text-xs font-medium text-[#6B655D]">
                        {{ 'lot.ownLotNotice' | translate }}
                      </div>
                    } @else {
                      <div class="space-y-4">
                        <div>
                          <label class="mb-1.5 block font-mono text-[11px] font-semibold uppercase tracking-wider text-[#6B655D]">
                            {{ 'lot.yourBid' | translate }}
                          </label>
                          <div class="flex gap-2">
                            <input
                              type="number"
                              [(ngModel)]="manualBidAmount"
                              (ngModelChange)="manualBidError.set(null)"
                              class="w-full rounded-sm border border-[#D6D0C4] px-3 py-2 font-mono text-sm tabular-nums focus:border-[#14532D] focus:outline-none"
                            />
                            <button
                              type="button"
                              [disabled]="submitting()"
                              (click)="submitManualBid()"
                              class="shrink-0 rounded-sm bg-[#14532D] px-5 py-2 text-sm font-semibold text-white transition-colors hover:bg-[#0F3D21] disabled:opacity-50"
                            >
                              {{ 'lot.placeBid' | translate }}
                            </button>
                          </div>
                          @if (manualBidError()) {
                            <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ manualBidError() }}</p>
                          }
                          <p class="mt-1.5 font-mono text-xs text-[#6B655D] tabular-nums">
                            {{ 'lot.minNext' | translate: { amount: '$' + item.minNextBid.toFixed(2) } }}
                          </p>
                        </div>

                        @if (item.buyNowPrice && item.currentPrice < item.buyNowPrice) {
                          <button
                            type="button"
                            [disabled]="submitting()"
                            (click)="executeBuyNow()"
                            class="w-full rounded-sm bg-[#171614] px-4 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-[#2C2A27] disabled:opacity-50"
                          >
                            {{ 'lot.buyNow' | translate: { amount: '$' + item.buyNowPrice.toFixed(2) } }}
                          </button>
                        }

                        <div class="border-t border-[#E5E0D8] pt-4">
                          <h3 class="font-mono text-[11px] font-semibold uppercase tracking-wider text-[#171614]">
                            {{ 'lot.proxyTitle' | translate }}
                          </h3>
                          <p class="mt-1 text-xs text-[#6B655D]">{{ 'lot.proxyHint' | translate }}</p>
                          <div class="mt-2.5 flex gap-2">
                            <input
                              type="number"
                              [(ngModel)]="proxyMaxAmount"
                              (ngModelChange)="proxyBidError.set(null)"
                              [placeholder]="'lot.proxyMax' | translate"
                              class="w-full rounded-sm border border-[#D6D0C4] px-3 py-2 font-mono text-sm tabular-nums focus:border-[#14532D] focus:outline-none"
                            />
                            <button
                              type="button"
                              [disabled]="submitting()"
                              (click)="submitProxyBid()"
                              class="shrink-0 rounded-sm border border-[#D6D0C4] bg-white px-4 py-2 text-xs font-semibold text-[#171614] hover:border-[#171614] disabled:opacity-50"
                            >
                              {{ 'lot.setProxy' | translate }}
                            </button>
                          </div>
                          @if (proxyBidError()) {
                            <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ proxyBidError() }}</p>
                          }
                        </div>
                      </div>
                    }
                  }
                </div>

                <div class="rounded-sm border border-[#E5E0D8] bg-white p-5">
                  <h2 class="mb-3 font-mono text-[11px] font-semibold uppercase tracking-[0.16em] text-[#6B655D]">
                    {{ 'lot.recentBids' | translate }}
                  </h2>
                  @if (bids().length === 0) {
                    <p class="text-xs text-[#6B655D]">{{ 'lot.noBids' | translate }}</p>
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-left text-xs">
                        <thead class="border-b border-[#E5E0D8] text-[#6B655D]">
                          <tr>
                            <th class="pb-2 font-medium">{{ 'lot.bidder' | translate }}</th>
                            <th class="pb-2 font-medium">{{ 'lot.amount' | translate }}</th>
                            <th class="pb-2 font-medium">{{ 'lot.type' | translate }}</th>
                            <th class="pb-2 text-right font-medium">{{ 'lot.time' | translate }}</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[#F0ECE4]">
                          @for (b of bids(); track b.id) {
                            <tr>
                              <td class="py-2.5 font-mono text-[#171614]">{{ b.maskedBidder }}</td>
                              <td class="py-2.5 font-mono font-semibold text-[#171614] tabular-nums">
                                \${{ b.amount | number: '1.2-2' }}
                              </td>
                              <td class="py-2.5 font-mono text-[11px] text-[#6B655D]">
                                {{ (b.isAutoBid ? 'lot.auto' : 'lot.manual') | translate }}
                              </td>
                              <td class="py-2.5 text-right font-mono text-[#6B655D] tabular-nums">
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
  readonly manualBidError = signal<string | null>(null);
  readonly proxyBidError = signal<string | null>(null);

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
    const validationError = this.validateBidAmount(this.manualBidAmount);
    if (validationError) {
      this.manualBidError.set(validationError);
      return;
    }

    this.manualBidError.set(null);
    this.submitting.set(true);
    this.conflictBanner.set(null);
    this.errorMessage.set(null);

    this.api.placeBid(this.lotId, this.manualBidAmount).subscribe({
      next: () => {
        this.manualBidError.set(null);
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
    const validationError = this.validateBidAmount(this.proxyMaxAmount);
    if (validationError) {
      this.proxyBidError.set(validationError);
      return;
    }

    this.proxyBidError.set(null);
    this.submitting.set(true);
    this.conflictBanner.set(null);
    this.errorMessage.set(null);

    this.api.placeProxyBid(this.lotId, this.proxyMaxAmount).subscribe({
      next: () => {
        this.proxyBidError.set(null);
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

  private validateBidAmount(value: unknown): string | null {
    if (value === null || value === undefined || value === '') {
      return this.i18n.t('validation.invalidBid');
    }

    const raw = String(value).trim();
    if (raw.length === 0) {
      return this.i18n.t('validation.invalidBid');
    }

    const num = typeof value === 'number' ? value : Number(raw);
    if (!Number.isFinite(num)) {
      return this.i18n.t('validation.invalidBid');
    }

    if (num <= 0) {
      return this.i18n.t('validation.positiveAmount');
    }

    const hasTooManyDecimals = /^-?\d+(\.\d+)?$/.test(raw)
      ? (raw.split('.')[1]?.length ?? 0) > 2
      : Math.abs(num - Number(num.toFixed(2))) > 1e-12;
    if (hasTooManyDecimals) {
      return this.i18n.t('validation.maxDecimalPlaces', { max: 2 });
    }

    const currentLot = this.lot();
    if (currentLot && num < currentLot.minNextBid) {
      return this.i18n.t('validation.bidBelowMin');
    }

    return null;
  }

  private triggerPriceFlash(): void {
    this.priceFlash.set(true);
    setTimeout(() => this.priceFlash.set(false), 1000);
  }
}
