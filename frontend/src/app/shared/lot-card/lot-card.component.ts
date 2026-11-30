import { CommonModule } from '@angular/common';
import { Component, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { environment } from '../../../environments/environment';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { LotSummaryDto } from '../../core/models/api.models';
import { CountdownComponent } from '../countdown/countdown.component';

@Component({
  selector: 'app-lot-card',
  standalone: true,
  imports: [CommonModule, RouterLink, TranslatePipe, CountdownComponent],
  template: `
    <article class="group flex flex-col overflow-hidden rounded-lg border border-stone-200 bg-white transition-colors hover:border-stone-400">
      <a [routerLink]="['/lots', lot().id]" class="relative block aspect-[4/3] overflow-hidden bg-stone-100">
        @if (lot().thumbnailUrl) {
          <img
            [src]="imageUrl(lot().thumbnailUrl!)"
            [alt]="lot().title"
            class="h-full w-full object-cover transition-transform duration-300 group-hover:scale-[1.02]"
          />
        } @else {
          <div class="flex h-full w-full items-center justify-center border-b border-stone-200 bg-stone-100 text-xs font-medium uppercase tracking-widest text-stone-400">
            {{ categoryName() }}
          </div>
        }
        @if (lot().softCloseEnabled) {
          <span class="absolute left-3 top-3 rounded border border-amber-200 bg-amber-50 px-2 py-0.5 text-[11px] font-medium text-amber-900">
            {{ 'lot.softClose' | translate }}
          </span>
        }
      </a>

      <div class="flex flex-1 flex-col p-4">
        <div class="mb-2 flex items-center justify-between gap-2 text-xs text-stone-500">
          <span class="truncate font-medium uppercase tracking-wider">{{ categoryName() }}</span>
          <app-countdown [endsAt]="lot().endsAt" />
        </div>

        <a
          [routerLink]="['/lots', lot().id]"
          class="font-display mb-3 line-clamp-2 text-lg font-semibold leading-snug text-stone-950 hover:text-emerald-800"
        >
          {{ lot().title }}
        </a>

        <div class="mt-auto flex items-end justify-between border-t border-stone-100 pt-3">
          <div>
            <div class="text-[11px] uppercase tracking-wider text-stone-500">{{ 'lot.currentBid' | translate }}</div>
            <div class="font-mono text-lg font-semibold text-stone-950 tabular-nums">
              \${{ lot().currentPrice | number: '1.2-2' }}
            </div>
          </div>

          <div class="text-right">
            <div class="mb-1 font-mono text-xs text-stone-500 tabular-nums">
              {{ lot().bidsCount }} {{ 'lot.bidsCount' | translate }}
            </div>
            <a
              [routerLink]="['/lots', lot().id]"
              class="inline-flex items-center rounded bg-emerald-800 px-3 py-1.5 text-xs font-semibold text-white transition-colors hover:bg-emerald-900 focus-visible:outline-2 focus-visible:outline-emerald-800"
            >
              {{ 'lot.placeBid' | translate }}
            </a>
          </div>
        </div>
      </div>
    </article>
  `
})
export class LotCardComponent {
  private readonly i18n = inject(I18nService);
  readonly lot = input.required<LotSummaryDto>();

  categoryName(): string {
    return this.i18n.lang() === 'uk' ? this.lot().categoryNameUk : this.lot().categoryNameEn;
  }

  imageUrl(path: string): string {
    return path.startsWith('http') ? path : `${environment.uploadsBaseUrl}${path}`;
  }
}
