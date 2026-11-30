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
    <section class="border-b border-stone-200 bg-white">
      <div class="mx-auto grid max-w-7xl gap-10 px-4 py-12 sm:px-6 lg:grid-cols-12 lg:items-center lg:px-8 lg:py-16">
        <div class="lg:col-span-7">
          <p class="mb-3 font-mono text-xs font-semibold uppercase tracking-widest text-emerald-800">
            {{ 'home.kicker' | translate }}
          </p>
          <h1 class="font-display mb-5 text-4xl font-semibold tracking-tight text-stone-950 sm:text-5xl">
            {{ 'home.title' | translate }}
          </h1>
          <p class="mb-8 max-w-xl text-base leading-relaxed text-stone-600">
            {{ 'home.subtitle' | translate }}
          </p>
          <div class="flex flex-wrap gap-3">
            <a
              routerLink="/catalog"
              class="rounded bg-emerald-800 px-5 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-emerald-900"
            >
              {{ 'home.browseCatalog' | translate }}
            </a>
            <a
              [routerLink]="auth.isAuthenticated() ? '/lots/create' : '/register'"
              class="rounded border border-stone-300 bg-white px-5 py-2.5 text-sm font-semibold text-stone-900 transition-colors hover:bg-stone-100"
            >
              {{ 'home.sellLot' | translate }}
            </a>
          </div>
        </div>

        <div class="lg:col-span-5">
          @if (featuredLot(); as spotlight) {
            <div class="overflow-hidden rounded-lg border border-stone-200 bg-stone-50">
              <div class="flex items-center justify-between border-b border-stone-200 bg-stone-100 px-4 py-2.5">
                <span class="font-mono text-[11px] font-semibold uppercase tracking-wider text-stone-700">
                  {{ 'home.featuredLabel' | translate }}
                </span>
                <app-countdown [endsAt]="spotlight.endsAt" />
              </div>
              <a [routerLink]="['/lots', spotlight.id]" class="block aspect-[16/10] bg-stone-200">
                @if (spotlight.thumbnailUrl) {
                  <img [src]="imageUrl(spotlight.thumbnailUrl)" [alt]="spotlight.title" class="h-full w-full object-cover" />
                } @else {
                  <div class="flex h-full w-full items-center justify-center text-xs uppercase tracking-widest text-stone-400">
                    {{ categoryName(spotlight) }}
                  </div>
                }
              </a>
              <div class="flex items-center justify-between gap-4 p-4">
                <div class="min-w-0">
                  <div class="font-display truncate text-lg font-semibold text-stone-950">{{ spotlight.title }}</div>
                  <div class="font-mono text-sm font-semibold text-emerald-800 tabular-nums">
                    \${{ spotlight.currentPrice | number: '1.2-2' }}
                  </div>
                </div>
                <a
                  [routerLink]="['/lots', spotlight.id]"
                  class="shrink-0 rounded bg-stone-950 px-3.5 py-2 text-xs font-semibold text-white hover:bg-stone-800"
                >
                  {{ 'lot.placeBid' | translate }}
                </a>
              </div>
            </div>
          } @else {
            <div class="rounded-lg border border-dashed border-stone-300 bg-stone-50 p-10 text-center text-sm text-stone-500">
              {{ 'home.emptyLots' | translate }}
            </div>
          }
        </div>
      </div>
    </section>

    <section class="mx-auto max-w-7xl px-4 py-12 sm:px-6 lg:px-8">
      <div class="mb-8 flex flex-wrap items-end justify-between gap-4 border-b border-stone-200 pb-4">
        <div>
          <h2 class="font-display text-2xl font-semibold text-stone-950">
            {{ 'home.hotLotsTitle' | translate }}
          </h2>
          <p class="mt-1 text-sm text-stone-600">{{ 'home.hotLotsSubtitle' | translate }}</p>
        </div>
        <a routerLink="/catalog" class="text-sm font-semibold text-emerald-800 hover:text-emerald-950">
          {{ 'home.viewAll' | translate }} →
        </a>
      </div>

      @if (loading()) {
        <div class="py-12 text-center text-sm text-stone-500">{{ 'common.loading' | translate }}</div>
      } @else if (hotLots().length === 0) {
        <div class="rounded-lg border border-stone-200 bg-white p-10 text-center text-sm text-stone-500">
          {{ 'home.emptyLots' | translate }}
        </div>
      } @else {
        <div class="grid gap-6 sm:grid-cols-2 lg:grid-cols-4">
          @for (lot of hotLots(); track lot.id) {
            <app-lot-card [lot]="lot" />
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
