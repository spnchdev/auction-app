import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, TranslatePipe],
  template: `
    <header class="sticky top-0 z-40 border-b border-[#E5E0D8] bg-[#F7F5F0]">
      <div class="mx-auto flex max-w-7xl items-center justify-between gap-4 px-4 py-3.5 sm:px-6 lg:px-8">
        <div class="flex items-center gap-10">
          <a routerLink="/" class="font-display text-xl font-semibold tracking-tight text-[#171614]">
            {{ 'nav.brand' | translate }}
          </a>

          <nav class="hidden items-center gap-7 text-sm font-medium text-[#6B655D] md:flex">
            <a
              routerLink="/"
              routerLinkActive="text-[#171614] border-b border-[#171614]"
              [routerLinkActiveOptions]="{ exact: true }"
              class="pb-0.5 transition-colors hover:text-[#171614]"
            >
              {{ 'nav.home' | translate }}
            </a>
            <a
              routerLink="/catalog"
              routerLinkActive="text-[#171614] border-b border-[#171614]"
              class="pb-0.5 transition-colors hover:text-[#171614]"
            >
              {{ 'nav.catalog' | translate }}
            </a>
            @if (auth.isAuthenticated()) {
              <a
                routerLink="/lots/create"
                routerLinkActive="text-[#171614] border-b border-[#171614]"
                class="pb-0.5 transition-colors hover:text-[#171614]"
              >
                {{ 'nav.createLot' | translate }}
              </a>
              <a
                routerLink="/profile"
                routerLinkActive="text-[#171614] border-b border-[#171614]"
                class="pb-0.5 transition-colors hover:text-[#171614]"
              >
                {{ 'nav.profile' | translate }}
              </a>
              <a
                routerLink="/profile/invoices"
                routerLinkActive="text-[#171614] border-b border-[#171614]"
                class="pb-0.5 transition-colors hover:text-[#171614]"
              >
                {{ 'nav.invoices' | translate }}
              </a>
            }
          </nav>
        </div>

        <div class="flex items-center gap-4">
          <button
            type="button"
            (click)="i18n.toggleLanguage()"
            class="font-mono text-xs font-medium tracking-wider text-[#6B655D] transition-colors hover:text-[#171614]"
            aria-label="Toggle language"
          >
            <span [class.text-[#171614]]="i18n.lang() === 'en'" [class.font-semibold]="i18n.lang() === 'en'">EN</span>
            <span class="mx-1 text-[#C8C1B6]">/</span>
            <span [class.text-[#171614]]="i18n.lang() === 'uk'" [class.font-semibold]="i18n.lang() === 'uk'">UK</span>
          </button>

          @if (auth.isAuthenticated()) {
            @if (auth.profile(); as user) {
              <a
                routerLink="/profile"
                class="hidden items-center gap-2.5 border-l border-[#E5E0D8] pl-4 text-xs sm:inline-flex"
              >
                <span class="font-medium text-[#171614]">{{ user.fullName }}</span>
                <span class="font-mono font-semibold text-[#14532D] tabular-nums">
                  \${{ user.balance | number: '1.2-2' }}
                </span>
              </a>
            }
            <button
              type="button"
              (click)="auth.logout()"
              class="hidden text-xs font-semibold text-[#6B655D] transition-colors hover:text-[#171614] sm:inline-flex"
            >
              {{ 'nav.logout' | translate }}
            </button>
          } @else {
            <a
              routerLink="/login"
              class="hidden text-xs font-semibold text-[#171614] transition-colors hover:text-[#14532D] sm:inline-flex"
            >
              {{ 'nav.login' | translate }}
            </a>
            <a
              routerLink="/register"
              class="hidden rounded-sm bg-[#14532D] px-3.5 py-1.5 text-xs font-semibold text-white transition-colors hover:bg-[#0F3D21] sm:inline-flex"
            >
              {{ 'nav.register' | translate }}
            </a>
          }

          <button
            type="button"
            (click)="mobileOpen.set(!mobileOpen())"
            class="inline-flex items-center p-1.5 text-[#171614] md:hidden"
            aria-label="Menu"
          >
            <svg class="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M4 6h16M4 12h16M4 18h16" />
            </svg>
          </button>
        </div>
      </div>

      @if (mobileOpen()) {
        <div class="border-t border-[#E5E0D8] bg-[#F7F5F0] px-4 py-3 md:hidden">
          <div class="flex flex-col gap-2 text-sm font-medium text-[#171614]">
            <a routerLink="/" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.home' | translate }}</a>
            <a routerLink="/catalog" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.catalog' | translate }}</a>
            @if (auth.isAuthenticated()) {
              <a routerLink="/lots/create" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.createLot' | translate }}</a>
              <a routerLink="/profile" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.profile' | translate }}</a>
              <a routerLink="/profile/invoices" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.invoices' | translate }}</a>
              <button type="button" (click)="auth.logout(); mobileOpen.set(false)" class="py-1 text-left text-[#9A3412]">
                {{ 'nav.logout' | translate }}
              </button>
            } @else {
              <a routerLink="/login" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.login' | translate }}</a>
              <a routerLink="/register" (click)="mobileOpen.set(false)" class="py-1 text-[#14532D]">{{ 'nav.register' | translate }}</a>
            }
          </div>
        </div>
      }
    </header>
  `
})
export class NavbarComponent {
  readonly i18n = inject(I18nService);
  readonly auth = inject(AuthService);
  readonly mobileOpen = signal(false);
}
