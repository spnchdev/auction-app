import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { environment } from '../../../environments/environment';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { LotSummaryDto } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';
import { CountdownComponent } from '../../shared/countdown/countdown.component';
import { LotCardComponent } from '../../shared/lot-card/lot-card.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule, RouterLink, TranslatePipe, LotCardComponent, CountdownComponent],
  template: `
    <section class="border-b border-[#E5E0D8]">
      <div class="mx-auto grid max-w-7xl gap-10 px-4 py-12 sm:px-6 lg:grid-cols-12 lg:items-center lg:px-8 lg:py-16">
        <div class="lg:col-span-6">
          <p class="mb-4 font-mono text-[11px] font-medium uppercase tracking-[0.2em] text-[#6B655D]">
            {{ 'home.kicker' | translate }}
          </p>
          <h1 class="font-display mb-5 text-4xl font-medium leading-[1.1] tracking-tight text-[#171614] sm:text-5xl lg:text-[3.25rem]">
            {{ 'home.title' | translate }}
          </h1>
          <p class="mb-8 max-w-lg text-base leading-relaxed text-[#6B655D]">
            {{ 'home.subtitle' | translate }}
          </p>
          <div class="flex flex-wrap items-center gap-4">
            <a
              routerLink="/catalog"
              class="rounded-sm bg-[#14532D] px-6 py-3 text-sm font-semibold text-white transition-colors hover:bg-[#0F3D21]"
            >
              {{ 'home.browseCatalog' | translate }}
            </a>
            <a
              [routerLink]="auth.isAuthenticated() ? '/lots/create' : '/register'"
              class="rounded-sm border border-[#D6D0C4] bg-white px-6 py-3 text-sm font-semibold text-[#171614] transition-colors hover:border-[#171614]"
            >
              {{ 'home.sellLot' | translate }}
            </a>
          </div>
        </div>

        <div class="lg:col-span-6">
          @if (featuredLot(); as spotlight) {
            <div class="group">
              <a [routerLink]="['/lots', spotlight.id]" class="block aspect-[16/11] overflow-hidden bg-[#ECE8E0]">
                @if (spotlight.thumbnailUrl) {
                  <img
                    [src]="imageUrl(spotlight.thumbnailUrl)"
                    [alt]="spotlight.title"
                    class="h-full w-full object-cover transition-transform duration-500 ease-out group-hover:scale-[1.02]"
                  />
                } @else {
                  <div class="flex h-full w-full items-center justify-center font-mono text-xs uppercase tracking-[0.2em] text-[#6B655D]">
                    {{ categoryName(spotlight) }}
                  </div>
                }
              </a>
              <div class="mt-3 flex items-baseline justify-between gap-4 border-t border-[#E5E0D8] pt-3">
                <div class="min-w-0">
                  <div class="mb-0.5 flex items-center gap-3 font-mono text-[11px] uppercase tracking-wider text-[#6B655D]">
                    <span>{{ 'home.featuredLabel' | translate }}</span>
                    <span>·</span>
                    <app-countdown [endsAt]="spotlight.endsAt" />
                  </div>
                  <a
                    [routerLink]="['/lots', spotlight.id]"
                    class="font-display block truncate text-xl font-medium text-[#171614] hover:text-[#14532D]"
                  >
                    {{ spotlight.title }}
                  </a>
                </div>
                <div class="shrink-0 text-right">
                  <div class="font-mono text-lg font-semibold text-[#171614] tabular-nums">
                    \${{ spotlight.currentPrice | number: '1.2-2' }}
                  </div>
                  <a
                    [routerLink]="['/lots', spotlight.id]"
                    class="text-xs font-semibold text-[#14532D] hover:text-[#0F3D21]"
                  >
                    {{ 'lot.placeBid' | translate }} →
                  </a>
                </div>
              </div>
            </div>
          } @else {
            <div class="flex aspect-[16/11] items-center justify-center border border-[#E5E0D8] bg-[#ECE8E0] p-10 text-center text-sm text-[#6B655D]">
              {{ 'home.emptyLots' | translate }}
            </div>
          }
        </div>
      </div>
    </section>

    <section class="mx-auto max-w-7xl px-4 py-12 sm:px-6 lg:px-8">
      <div class="mb-8 flex flex-wrap items-end justify-between gap-4 border-b border-[#E5E0D8] pb-4">
        <div>
          <h2 class="font-display text-2xl font-medium text-[#171614]">
            {{ 'home.hotLotsTitle' | translate }}
          </h2>
          <p class="mt-1 text-sm text-[#6B655D]">{{ 'home.hotLotsSubtitle' | translate }}</p>
        </div>
        <a routerLink="/catalog" class="text-xs font-semibold uppercase tracking-wider text-[#14532D] hover:text-[#0F3D21]">
          {{ 'home.viewAll' | translate }} →
        </a>
      </div>

      @if (loading()) {
        <div class="py-12 text-center text-sm text-[#6B655D]">{{ 'common.loading' | translate }}</div>
      } @else if (hotLots().length === 0) {
        <div class="border-b border-[#E5E0D8] py-12 text-center text-sm text-[#6B655D]">
          {{ 'home.emptyLots' | translate }}
        </div>
      } @else {
        <div class="grid gap-x-6 gap-y-10 sm:grid-cols-2 lg:grid-cols-4">
          @for (lot of hotLots(); track lot.id; let idx = $index) {
            <app-lot-card [lot]="lot" [index]="idx + 1" />
          }
        </div>
      }
    </section>
  `
})
export class HomeComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly i18n = inject(I18nService);
  readonly auth = inject(AuthService);

  readonly hotLots = signal<LotSummaryDto[]>([]);
  readonly featuredLot = signal<LotSummaryDto | null>(null);
  readonly loading = signal(true);

  ngOnInit(): void {
    this.api.getHotLots(4).subscribe({
      next: (res) => {
        this.hotLots.set(res.items);
        this.featuredLot.set(res.items[0] ?? null);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  categoryName(lot: LotSummaryDto): string {
    return this.i18n.lang() === 'uk' ? lot.categoryNameUk : lot.categoryNameEn;
  }

  imageUrl(path: string): string {
    return path.startsWith('http') ? path : `${environment.uploadsBaseUrl}${path}`;
  }
}
