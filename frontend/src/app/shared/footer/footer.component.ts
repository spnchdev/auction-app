import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '../../core/i18n/translate.pipe';

@Component({
  selector: 'app-footer',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <footer class="mt-20 border-t border-[#E5E0D8] bg-[#F7F5F0]">
      <div class="mx-auto flex max-w-7xl flex-col items-start justify-between gap-4 px-4 py-8 text-xs text-[#6B655D] sm:flex-row sm:items-center sm:px-6 lg:px-8">
        <div class="flex items-center gap-4">
          <span class="font-display text-sm font-semibold text-[#171614]">
            {{ 'nav.brand' | translate }}
          </span>
          <span class="font-mono text-[11px] uppercase tracking-wider">EST. 2026</span>
        </div>

        <div class="flex flex-wrap items-center gap-6 font-medium">
          <a routerLink="/catalog" class="transition-colors hover:text-[#171614]">
            {{ 'nav.catalog' | translate }}
          </a>
          <a routerLink="/lots/create" class="transition-colors hover:text-[#171614]">
            {{ 'nav.createLot' | translate }}
          </a>
          <a routerLink="/profile" class="transition-colors hover:text-[#171614]">
            {{ 'nav.profile' | translate }}
          </a>
        </div>
      </div>
    </footer>
  `
})
export class FooterComponent {}
