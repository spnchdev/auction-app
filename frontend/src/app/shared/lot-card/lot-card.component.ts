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
    <article class="group flex flex-col">
      <a
        [routerLink]="['/lots', lot().id]"
        class="relative mb-3 block aspect-[4/3] overflow-hidden bg-[#ECE8E0]"
      >
        @if (lot().thumbnailUrl) {
          <img
            [src]="imageUrl(lot().thumbnailUrl!)"
            [alt]="lot().title"
            class="h-full w-full object-cover transition-transform duration-500 ease-out group-hover:scale-[1.03]"
          />
        } @else {
          <div class="flex h-full w-full items-center justify-center text-[11px] font-mono uppercase tracking-[0.2em] text-[#6B655D]">
            {{ categoryName() }}
          </div>
        }
      </a>

      <div class="mb-1.5 flex items-center justify-between gap-2">
        <span class="truncate font-mono text-[11px] uppercase tracking-[0.14em] text-[#6B655D]">
          LOT {{ lotCode() }} · {{ categoryName() }}
        </span>
        <app-countdown [endsAt]="lot().endsAt" />
      </div>

      <a
        [routerLink]="['/lots', lot().id]"
        class="font-display mb-4 line-clamp-2 text-lg font-medium leading-snug text-[#171614] transition-colors group-hover:text-[#14532D]"
      >
        {{ lot().title }}
      </a>

      <div class="mt-auto flex items-baseline justify-between border-t border-[#E5E0D8] pt-3">
        <div>
          <div class="text-[11px] uppercase tracking-wider text-[#6B655D]">
            {{ 'lot.currentBid' | translate }}
          </div>
          <div class="font-mono text-base font-semibold text-[#171614] tabular-nums">
            \${{ lot().currentPrice | number: '1.2-2' }}
          </div>
        </div>

        <div class="flex items-center gap-3">
          <span class="font-mono text-xs text-[#6B655D] tabular-nums">
            {{ lot().bidsCount }} {{ 'lot.bidsCount' | translate }}
          </span>
          <a
            [routerLink]="['/lots', lot().id]"
            class="text-xs font-semibold text-[#14532D] transition-colors hover:text-[#0F3D21]"
          >
            {{ 'lot.placeBid' | translate }} →
          </a>
        </div>
      </div>
    </article>
  `
})
export class LotCardComponent {
  private readonly i18n = inject(I18nService);
  readonly lot = input.required<LotSummaryDto>();
  readonly index = input<number | null>(null);

  lotCode(): string {
    const idx = this.index();
    if (idx !== null) {
      return idx.toString().padStart(3, '0');
    }
    return this.lot().id.slice(0, 4).toUpperCase();
  }

  categoryName(): string {
    return this.i18n.lang() === 'uk' ? this.lot().categoryNameUk : this.lot().categoryNameEn;
  }

  imageUrl(path: string): string {
    return path.startsWith('http') ? path : `${environment.uploadsBaseUrl}${path}`;
  }
}
