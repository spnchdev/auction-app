import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, takeUntil } from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { CategoryDto, LotSummaryDto } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { LotCardComponent } from '../../shared/lot-card/lot-card.component';

@Component({
  selector: 'app-catalog',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, LotCardComponent],
  template: `
    <div class="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
      <div class="mb-6 flex flex-wrap items-end justify-between gap-4 border-b border-stone-200 pb-4">
        <div>
          <h1 class="font-display text-3xl font-semibold text-stone-950">
            {{ 'catalog.title' | translate }}
          </h1>
          <p class="mt-1 font-mono text-xs text-stone-500 tabular-nums">
            {{ 'catalog.results' | translate: { count: totalCount() } }}
          </p>
        </div>

        <div class="flex items-center gap-2">
          <button
            type="button"
            (click)="filtersOpen.set(!filtersOpen())"
            class="rounded border border-stone-300 bg-white px-3 py-1.5 text-xs font-semibold text-stone-800 lg:hidden"
          >
            {{ 'catalog.filters' | translate }}
          </button>
          <label class="text-xs font-semibold uppercase tracking-wider text-stone-600">
            {{ 'catalog.sortBy' | translate }}
          </label>
          <select
            [(ngModel)]="sortBy"
            (ngModelChange)="onFilterChange()"
            class="rounded border border-stone-300 bg-white px-3 py-1.5 text-sm text-stone-900 focus:border-emerald-800 focus:outline-none"
          >
            <option value="popularity">{{ 'catalog.sortPopularity' | translate }}</option>
            <option value="endingSoon">{{ 'catalog.sortEndingSoon' | translate }}</option>
            <option value="priceAsc">{{ 'catalog.sortPriceAsc' | translate }}</option>
            <option value="priceDesc">{{ 'catalog.sortPriceDesc' | translate }}</option>
            <option value="newest">{{ 'catalog.sortNewest' | translate }}</option>
          </select>
        </div>
      </div>

      <div class="grid gap-8 lg:grid-cols-12">
        <aside class="lg:col-span-3" [class.hidden]="!filtersOpen()" class="lg:block">
          <div class="rounded-lg border border-stone-200 bg-stone-100 p-4 space-y-4">
            <div class="flex items-center justify-between">
              <h2 class="text-xs font-bold uppercase tracking-wider text-stone-700">
                {{ 'catalog.filters' | translate }}
              </h2>
              <button
                type="button"
                (click)="clearFilters()"
                class="text-xs font-semibold text-emerald-800 hover:underline"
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
                class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm text-stone-950 focus:border-emerald-800 focus:outline-none"
              />
            </div>

            <div>
              <label class="mb-1 block text-xs font-semibold text-stone-700">
                {{ 'catalog.category' | translate }}
              </label>
              <select
                [(ngModel)]="categoryId"
                (ngModelChange)="onFilterChange()"
                class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm text-stone-950 focus:border-emerald-800 focus:outline-none"
              >
                <option value="">{{ 'catalog.allCategories' | translate }}</option>
                @for (cat of categories(); track cat.id) {
                  <option [value]="cat.id">{{ i18n.lang() === 'uk' ? cat.nameUk : cat.nameEn }}</option>
                }
              </select>
            </div>

            <div class="grid grid-cols-2 gap-2">
              <div>
                <label class="mb-1 block text-xs font-semibold text-stone-700">
                  {{ 'catalog.minPrice' | translate }}
                </label>
                <input
                  type="number"
                  [(ngModel)]="minPrice"
                  (ngModelChange)="onFilterChange()"
                  class="w-full rounded border border-stone-300 bg-white px-2.5 py-1.5 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
                />
              </div>
              <div>
                <label class="mb-1 block text-xs font-semibold text-stone-700">
                  {{ 'catalog.maxPrice' | translate }}
                </label>
                <input
                  type="number"
                  [(ngModel)]="maxPrice"
                  (ngModelChange)="onFilterChange()"
                  class="w-full rounded border border-stone-300 bg-white px-2.5 py-1.5 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
                />
              </div>
            </div>

            <div>
              <span class="mb-2 block text-xs font-semibold text-stone-700">
                {{ 'catalog.status' | translate }}
              </span>
              <div class="space-y-1.5 text-sm text-stone-800">
                <label class="flex items-center gap-2">
                  <input type="checkbox" [(ngModel)]="statusActive" (ngModelChange)="onFilterChange()" class="accent-emerald-800" />
                  {{ 'catalog.statusActive' | translate }}
                </label>
                <label class="flex items-center gap-2">
                  <input type="checkbox" [(ngModel)]="statusScheduled" (ngModelChange)="onFilterChange()" class="accent-emerald-800" />
                  {{ 'catalog.statusScheduled' | translate }}
                </label>
                <label class="flex items-center gap-2">
                  <input type="checkbox" [(ngModel)]="statusSold" (ngModelChange)="onFilterChange()" class="accent-emerald-800" />
                  {{ 'catalog.statusSold' | translate }}
                </label>
                <label class="flex items-center gap-2">
                  <input type="checkbox" [(ngModel)]="statusUnsold" (ngModelChange)="onFilterChange()" class="accent-emerald-800" />
                  {{ 'catalog.statusUnsold' | translate }}
                </label>
                <label class="flex items-center gap-2">
                  <input type="checkbox" [(ngModel)]="statusEnded" (ngModelChange)="onFilterChange()" class="accent-emerald-800" />
                  {{ 'catalog.statusEnded' | translate }}
                </label>
              </div>
            </div>
          </div>
        </aside>

        <main class="lg:col-span-9">
          @if (loading()) {
            <div class="py-12 text-center text-sm text-stone-500">{{ 'common.loading' | translate }}</div>
          } @else if (lots().length === 0) {
            <div class="rounded-lg border border-stone-200 bg-white p-12 text-center text-sm text-stone-500">
              {{ 'home.emptyLots' | translate }}
            </div>
          } @else {
            <div class="grid gap-6 sm:grid-cols-2 xl:grid-cols-3">
              @for (lot of lots(); track lot.id) {
                <app-lot-card [lot]="lot" />
              }
            </div>

            @if (totalPages() > 1) {
              <div class="mt-8 flex items-center justify-between border-t border-stone-200 pt-4">
                <button
                  type="button"
                  [disabled]="page <= 1"
                  (click)="goToPage(page - 1)"
                  class="rounded border border-stone-300 bg-white px-3 py-1.5 text-xs font-semibold text-stone-800 hover:bg-stone-100 disabled:opacity-40"
                >
                  {{ 'catalog.prev' | translate }}
                </button>

                <span class="font-mono text-xs text-stone-600 tabular-nums">
                  {{ 'catalog.pageOf' | translate: { page: page, total: totalPages() } }}
                </span>

                <button
                  type="button"
                  [disabled]="page >= totalPages()"
                  (click)="goToPage(page + 1)"
                  class="rounded border border-stone-300 bg-white px-3 py-1.5 text-xs font-semibold text-stone-800 hover:bg-stone-100 disabled:opacity-40"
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
    this.loadLots();
  }

  goToPage(nextPage: number): void {
    this.page = nextPage;
    this.loadLots();
  }

  private loadLots(): void {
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
          this.loading.set(false);
        },
        error: () => this.loading.set(false)
      });
  }
}
