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
    <header class="sticky top-0 z-40 border-b border-stone-200 bg-white">
      <div class="mx-auto flex max-w-7xl items-center justify-between gap-4 px-4 py-3 sm:px-6 lg:px-8">
        <div class="flex items-center gap-8">
          <a routerLink="/" class="font-display text-xl font-bold tracking-tight text-stone-950">
            {{ 'nav.brand' | translate }}
          </a>

          <nav class="hidden items-center gap-6 text-sm font-medium text-stone-700 md:flex">
            <a routerLink="/" routerLinkActive="text-emerald-800 font-semibold" [routerLinkActiveOptions]="{ exact: true }" class="hover:text-stone-950">
              {{ 'nav.home' | translate }}
            </a>
            <a routerLink="/catalog" routerLinkActive="text-emerald-800 font-semibold" class="hover:text-stone-950">
              {{ 'nav.catalog' | translate }}
            </a>
            @if (auth.isAuthenticated()) {
              <a routerLink="/lots/create" routerLinkActive="text-emerald-800 font-semibold" class="hover:text-stone-950">
                {{ 'nav.createLot' | translate }}
              </a>
              <a routerLink="/profile" routerLinkActive="text-emerald-800 font-semibold" class="hover:text-stone-950">
                {{ 'nav.profile' | translate }}
              </a>
              <a routerLink="/profile/invoices" routerLinkActive="text-emerald-800 font-semibold" class="hover:text-stone-950">
                {{ 'nav.invoices' | translate }}
              </a>
            }
          </nav>
        </div>

        <div class="flex items-center gap-3">
          <button
            type="button"
            (click)="i18n.toggleLanguage()"
            class="rounded border border-stone-300 bg-stone-50 px-2.5 py-1 font-mono text-xs font-semibold text-stone-800 transition-colors hover:bg-stone-100 focus-visible:outline-2 focus-visible:outline-emerald-800"
            aria-label="Toggle language"
          >
            <span [class.text-emerald-800]="i18n.lang() === 'en'">EN</span>
            <span class="mx-1 text-stone-400">|</span>
            <span [class.text-emerald-800]="i18n.lang() === 'uk'">UK</span>
          </button>

          @if (auth.isAuthenticated()) {
            @if (auth.profile(); as user) {
              <a
                routerLink="/profile"
                class="hidden items-center gap-2 rounded border border-stone-200 bg-stone-50 px-3 py-1.5 text-xs sm:inline-flex"
              >
                <span class="font-medium text-stone-900">{{ user.fullName }}</span>
                <span class="text-stone-300">|</span>
                <span class="font-mono font-semibold text-emerald-800 tabular-nums">
                  \${{ user.balance | number: '1.2-2' }}
                </span>
              </a>
            }
            <button
              type="button"
              (click)="auth.logout()"
              class="hidden rounded border border-stone-300 bg-white px-3 py-1.5 text-xs font-semibold text-stone-800 hover:bg-stone-100 sm:inline-flex"
            >
              {{ 'nav.logout' | translate }}
            </button>
          } @else {
            <a
              routerLink="/login"
              class="hidden rounded border border-stone-300 bg-white px-3 py-1.5 text-xs font-semibold text-stone-800 hover:bg-stone-100 sm:inline-flex"
            >
              {{ 'nav.login' | translate }}
            </a>
            <a
              routerLink="/register"
              class="hidden rounded bg-emerald-800 px-3 py-1.5 text-xs font-semibold text-white hover:bg-emerald-900 sm:inline-flex"
            >
              {{ 'nav.register' | translate }}
            </a>
          }

          <button
            type="button"
            (click)="mobileOpen.set(!mobileOpen())"
            class="inline-flex items-center rounded border border-stone-300 p-1.5 text-stone-700 md:hidden"
            aria-label="Menu"
          >
            <svg class="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M4 6h16M4 12h16M4 18h16" />
            </svg>
          </button>
        </div>
      </div>

      @if (mobileOpen()) {
        <div class="border-t border-stone-200 bg-white px-4 py-3 md:hidden">
          <div class="flex flex-col gap-2 text-sm font-medium text-stone-800">
            <a routerLink="/" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.home' | translate }}</a>
            <a routerLink="/catalog" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.catalog' | translate }}</a>
            @if (auth.isAuthenticated()) {
              <a routerLink="/lots/create" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.createLot' | translate }}</a>
              <a routerLink="/profile" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.profile' | translate }}</a>
              <a routerLink="/profile/invoices" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.invoices' | translate }}</a>
              <button type="button" (click)="auth.logout(); mobileOpen.set(false)" class="py-1 text-left text-red-700">
                {{ 'nav.logout' | translate }}
              </button>
            } @else {
              <a routerLink="/login" (click)="mobileOpen.set(false)" class="py-1">{{ 'nav.login' | translate }}</a>
              <a routerLink="/register" (click)="mobileOpen.set(false)" class="py-1 text-emerald-800">{{ 'nav.register' | translate }}</a>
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
