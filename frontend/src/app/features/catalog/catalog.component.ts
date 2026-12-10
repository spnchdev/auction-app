import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, takeUntil } from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiProblemDetails, CategoryDto, LotSummaryDto } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { LotCardComponent } from '../../shared/lot-card/lot-card.component';

@Component({
  selector: 'app-catalog',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, LotCardComponent],
  template: `
    <div class="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div class="mb-8 flex flex-wrap items-end justify-between gap-4 border-b border-[#E5E0D8] pb-5">
        <div>
          <h1 class="font-display text-3xl font-medium text-[#171614]">
            {{ 'catalog.title' | translate }}
          </h1>
          <p class="mt-1 font-mono text-xs text-[#6B655D] tabular-nums">
            {{ 'catalog.results' | translate: { count: totalCount() } }}
          </p>
        </div>

        <div class="flex items-center gap-3">
          <button
            type="button"
            (click)="filtersOpen.set(!filtersOpen())"
            class="rounded-sm border border-[#D6D0C4] bg-white px-3 py-1.5 text-xs font-semibold text-[#171614] lg:hidden"
          >
            {{ 'catalog.filters' | translate }}
          </button>
          <label class="text-xs font-medium uppercase tracking-wider text-[#6B655D]">
            {{ 'catalog.sortBy' | translate }}
          </label>
          <select
            [(ngModel)]="sortBy"
            (ngModelChange)="onFilterChange()"
            class="rounded-sm border border-[#D6D0C4] bg-white px-3 py-1.5 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
          >
            <option value="popularity">{{ 'catalog.sortPopularity' | translate }}</option>
            <option value="endingSoon">{{ 'catalog.sortEndingSoon' | translate }}</option>
            <option value="priceAsc">{{ 'catalog.sortPriceAsc' | translate }}</option>
            <option value="priceDesc">{{ 'catalog.sortPriceDesc' | translate }}</option>
            <option value="newest">{{ 'catalog.sortNewest' | translate }}</option>
          </select>
        </div>
      </div>

      <div class="grid gap-10 lg:grid-cols-12">
        <aside class="lg:col-span-3 lg:block" [class.hidden]="!filtersOpen()">
          <div class="space-y-6 border-r-0 border-[#E5E0D8] lg:border-r lg:pr-6">
            <div class="flex items-center justify-between border-b border-[#E5E0D8] pb-2.5">
              <h2 class="font-mono text-[11px] font-semibold uppercase tracking-[0.16em] text-[#6B655D]">
                {{ 'catalog.filters' | translate }}
              </h2>
              <button
                type="button"
                (click)="clearFilters()"
                class="text-xs font-semibold text-[#14532D] hover:underline"
              >
                {{ 'catalog.clearFilters' | translate }}
              </button>
            </div>

            <div>
              <input
                type="text"
                [(ngModel)]="search"
                (ngModelChange)="searchInput$.next($event)"
                [placeholder]="'catalog.search' | translate"
                class="w-full rounded-sm border border-[#D6D0C4] bg-white px-3 py-2 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
              />
            </div>

            <div>
              <label class="mb-1.5 block text-xs font-semibold text-[#171614]">
                {{ 'catalog.category' | translate }}
              </label>
              <select
                [(ngModel)]="categoryId"
                (ngModelChange)="onFilterChange()"
                class="w-full rounded-sm border border-[#D6D0C4] bg-white px-3 py-2 text-sm text-[#171614] focus:border-[#14532D] focus:outline-none"
              >
                <option value="">{{ 'catalog.allCategories' | translate }}</option>
                @for (cat of categories(); track cat.id) {
                  <option [value]="cat.id">{{ i18n.lang() === 'uk' ? cat.nameUk : cat.nameEn }}</option>
                }
              </select>
            </div>

            <div>
              <div class="grid grid-cols-2 gap-3">
                <div>
                  <label class="mb-1.5 block text-xs font-semibold text-[#171614]">
                    {{ 'catalog.minPrice' | translate }}
                  </label>
                  <input
                    type="number"
                    [(ngModel)]="minPrice"
                    (ngModelChange)="onFilterChange()"
                    class="w-full rounded-sm border border-[#D6D0C4] bg-white px-2.5 py-1.5 font-mono text-sm tabular-nums focus:border-[#14532D] focus:outline-none"
                  />
                </div>
                <div>
                  <label class="mb-1.5 block text-xs font-semibold text-[#171614]">
                    {{ 'catalog.maxPrice' | translate }}
                  </label>
                  <input
                    type="number"
                    [(ngModel)]="maxPrice"
                    (ngModelChange)="onFilterChange()"
                    class="w-full rounded-sm border border-[#D6D0C4] bg-white px-2.5 py-1.5 font-mono text-sm tabular-nums focus:border-[#14532D] focus:outline-none"
                  />
                </div>
              </div>
              @if (priceRangeError()) {
                <p class="mt-1.5 text-xs text-[#991B1B]" role="alert">{{ priceRangeError() }}</p>
              }
            </div>

            <div>
              <span class="mb-2.5 block text-xs font-semibold text-[#171614]">
                {{ 'catalog.status' | translate }}
              </span>
              <div class="space-y-2 text-sm text-[#171614]">
                <label class="flex items-center gap-2.5">
                  <input type="checkbox" [(ngModel)]="statusActive" (ngModelChange)="onFilterChange()" class="accent-[#14532D]" />
                  {{ 'catalog.statusActive' | translate }}
                </label>
                <label class="flex items-center gap-2.5">
                  <input type="checkbox" [(ngModel)]="statusScheduled" (ngModelChange)="onFilterChange()" class="accent-[#14532D]" />
                  {{ 'catalog.statusScheduled' | translate }}
                </label>
                <label class="flex items-center gap-2.5">
                  <input type="checkbox" [(ngModel)]="statusSold" (ngModelChange)="onFilterChange()" class="accent-[#14532D]" />
                  {{ 'catalog.statusSold' | translate }}
                </label>
                <label class="flex items-center gap-2.5">
                  <input type="checkbox" [(ngModel)]="statusUnsold" (ngModelChange)="onFilterChange()" class="accent-[#14532D]" />
                  {{ 'catalog.statusUnsold' | translate }}
                </label>
                <label class="flex items-center gap-2.5">
                  <input type="checkbox" [(ngModel)]="statusEnded" (ngModelChange)="onFilterChange()" class="accent-[#14532D]" />
                  {{ 'catalog.statusEnded' | translate }}
                </label>
              </div>
            </div>
          </div>
        </aside>

        <main class="lg:col-span-9">
          @if (loadError()) {
            <div class="mb-4 rounded-sm border border-[#9A3412]/30 bg-[#FEF2F2] px-4 py-3 text-sm text-[#9A3412]" role="alert">
              {{ loadError() }}
            </div>
          }

          @if (loading()) {
            <div class="py-12 text-center text-sm text-[#6B655D]">{{ 'common.loading' | translate }}</div>
          } @else if (lots().length === 0 && !loadError()) {
            <div class="border-b border-[#E5E0D8] py-16 text-center text-sm text-[#6B655D]">
              {{ 'home.emptyLots' | translate }}
            </div>
          } @else if (lots().length > 0) {
            <div class="grid gap-x-6 gap-y-10 sm:grid-cols-2 xl:grid-cols-3">
              @for (lot of lots(); track lot.id; let idx = $index) {
                <app-lot-card [lot]="lot" [index]="(page - 1) * 12 + idx + 1" />
              }
            </div>

            @if (totalPages() > 1) {
              <div class="mt-10 flex items-center justify-between border-t border-[#E5E0D8] pt-5">
                <button
                  type="button"
                  [disabled]="page <= 1"
                  (click)="goToPage(page - 1)"
                  class="rounded-sm border border-[#D6D0C4] bg-white px-3.5 py-1.5 text-xs font-semibold text-[#171614] hover:border-[#171614] disabled:opacity-40"
                >
                  {{ 'catalog.prev' | translate }}
                </button>

                <span class="font-mono text-xs text-[#6B655D] tabular-nums">
                  {{ 'catalog.pageOf' | translate: { page: page, total: totalPages() } }}
                </span>

                <button
                  type="button"
                  [disabled]="page >= totalPages()"
                  (click)="goToPage(page + 1)"
                  class="rounded-sm border border-[#D6D0C4] bg-white px-3.5 py-1.5 text-xs font-semibold text-[#171614] hover:border-[#171614] disabled:opacity-40"
                >
                  {{ 'catalog.next' | translate }}
                </button>
              </div>
            }
          }
        </main>
      </div>
    </div>
  `
})
export class CatalogComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  private readonly destroy$ = new Subject<void>();
  readonly i18n = inject(I18nService);
  readonly searchInput$ = new Subject<string>();

  readonly categories = signal<CategoryDto[]>([]);
  readonly lots = signal<LotSummaryDto[]>([]);
  readonly totalCount = signal(0);
  readonly totalPages = signal(1);
  readonly loading = signal(true);
  readonly filtersOpen = signal(false);
  readonly priceRangeError = signal<string | null>(null);
  readonly loadError = signal<string | null>(null);

  search = '';
  categoryId = '';
  minPrice: number | null = null;
  maxPrice: number | null = null;
  sortBy = 'popularity';
  statusActive = true;
  statusScheduled = true;
  statusSold = false;
  statusUnsold = false;
  statusEnded = false;
  page = 1;

  ngOnInit(): void {
    this.api.getCategories().subscribe((cats) => this.categories.set(cats));

    this.searchInput$.pipe(debounceTime(300), takeUntil(this.destroy$)).subscribe(() => {
      this.page = 1;
      this.loadLots();
    });

    this.loadLots();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  onFilterChange(): void {
    this.page = 1;
    this.loadLots();
  }

  clearFilters(): void {
    this.search = '';
    this.categoryId = '';
    this.minPrice = null;
    this.maxPrice = null;
    this.sortBy = 'popularity';
    this.statusActive = true;
    this.statusScheduled = true;
    this.statusSold = false;
    this.statusUnsold = false;
    this.statusEnded = false;
    this.page = 1;
    this.priceRangeError.set(null);
    this.loadError.set(null);
    this.loadLots();
  }

  goToPage(nextPage: number): void {
    this.page = nextPage;
    this.loadLots();
  }

  private validatePriceRange(): boolean {
    const rawMin = this.minPrice as number | string | null | undefined;
    const rawMax = this.maxPrice as number | string | null | undefined;
    const min = rawMin === null || rawMin === undefined || rawMin === '' ? null : Number(rawMin);
    const max = rawMax === null || rawMax === undefined || rawMax === '' ? null : Number(rawMax);

    if ((min !== null && (!Number.isFinite(min) || min < 0)) || (max !== null && (!Number.isFinite(max) || max < 0))) {
      this.priceRangeError.set(this.i18n.t('validation.min', { min: 0 }));
      return false;
    }

    if (min !== null && max !== null && min > max) {
      this.priceRangeError.set(this.i18n.t('validation.invalidPriceRange'));
      return false;
    }

    this.priceRangeError.set(null);
    return true;
  }

  private loadLots(): void {
    if (!this.validatePriceRange()) {
      this.loading.set(false);
      return;
    }

    this.loadError.set(null);
    this.loading.set(true);
    const statuses: string[] = [];
    if (this.statusActive) statuses.push('Active');
    if (this.statusScheduled) statuses.push('Scheduled');
    if (this.statusSold) statuses.push('Sold');
    if (this.statusUnsold) statuses.push('Unsold');
    if (this.statusEnded) statuses.push('Ended');

    this.api
      .queryLots({
        search: this.search.trim() || undefined,
        categoryId: this.categoryId || undefined,
        status: statuses.join(',') || undefined,
        minPrice: this.minPrice,
        maxPrice: this.maxPrice,
        sortBy: this.sortBy,
        page: this.page,
        pageSize: 12
      })
      .subscribe({
        next: (res) => {
          this.lots.set(res.items);
          this.totalCount.set(res.totalCount);
          this.totalPages.set(Math.max(1, res.totalPages));
          this.loadError.set(null);
          this.loading.set(false);
        },
        error: (err: HttpErrorResponse) => {
          const problem = err?.error as ApiProblemDetails | undefined;
          this.loadError.set(problem?.detail || this.i18n.t('common.errorGeneric'));
          this.loading.set(false);
        }
      });
  }
}
