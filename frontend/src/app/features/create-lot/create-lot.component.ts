import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { of, switchMap } from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiProblemDetails, CategoryDto } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-create-lot',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, FormsModule, RouterLink, TranslatePipe],
  template: `
    <div class="mx-auto max-w-3xl px-4 py-8 sm:px-6">
      <div class="mb-6 border-b border-stone-200 pb-4">
        <h1 class="font-display text-3xl font-semibold text-stone-950">
          {{ 'create.title' | translate }}
        </h1>
        <p class="mt-1 text-sm text-stone-600">{{ 'create.subtitle' | translate }}</p>
      </div>

      @if (errorMessage()) {
        <div class="mb-4 rounded border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800">
          {{ errorMessage() }}
        </div>
      }

      <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-6 rounded-lg border border-stone-200 bg-white p-6">
        <div>
          <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
            {{ 'create.lotTitle' | translate }}
          </label>
          <input
            type="text"
            formControlName="title"
            class="w-full rounded border border-stone-300 px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
          />
        </div>

        <div>
          <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
            {{ 'create.description' | translate }}
          </label>
          <textarea
            rows="4"
            formControlName="description"
            class="w-full rounded border border-stone-300 px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
          ></textarea>
        </div>

        <div class="grid gap-4 sm:grid-cols-2">
          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.category' | translate }}
            </label>
            <select
              formControlName="categoryId"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
            >
              @for (cat of categories(); track cat.id) {
                <option [value]="cat.id">{{ i18n.lang() === 'uk' ? cat.nameUk : cat.nameEn }}</option>
              }
            </select>
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.condition' | translate }}
            </label>
            <select
              formControlName="itemCondition"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
            >
              <option value="New">New</option>
              <option value="LikeNew">LikeNew</option>
              <option value="Used">Used</option>
              <option value="Vintage">Vintage</option>
              <option value="ForParts">ForParts</option>
            </select>
          </div>
        </div>

        <div class="grid gap-4 sm:grid-cols-2">
          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.startPrice' | translate }}
            </label>
            <input
              type="number"
              formControlName="startPrice"
              class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
            />
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.bidStep' | translate }}
            </label>
            <input
              type="number"
              formControlName="bidStep"
              class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
            />
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.reservePrice' | translate }}
            </label>
            <input
              type="number"
              formControlName="reservePrice"
              class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
            />
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.buyNowPrice' | translate }}
            </label>
            <input
              type="number"
              formControlName="buyNowPrice"
              class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm tabular-nums focus:border-emerald-800 focus:outline-none"
            />
          </div>
        </div>

        <div class="grid gap-4 sm:grid-cols-2 sm:items-end">
          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.duration' | translate }}
            </label>
            <select
              formControlName="durationHours"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
            >
              <option [ngValue]="1">1 hour</option>
              <option [ngValue]="3">3 hours</option>
              <option [ngValue]="6">6 hours</option>
              <option [ngValue]="12">12 hours</option>
              <option [ngValue]="24">1 day</option>
              <option [ngValue]="72">3 days</option>
              <option [ngValue]="168">7 days</option>
              <option [ngValue]="336">14 days</option>
            </select>
          </div>

          <label class="flex items-center gap-2 pb-2 text-sm text-stone-800">
            <input type="checkbox" formControlName="softCloseEnabled" class="accent-emerald-800" />
            {{ 'create.softClose' | translate }}
          </label>
        </div>

        <div class="space-y-2 border-t border-stone-100 pt-4">
          <div class="flex items-center justify-between">
            <span class="text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.attributes' | translate }}
            </span>
            <button type="button" (click)="addAttributeRow()" class="text-xs font-semibold text-emerald-800 hover:underline">
              {{ 'create.addAttr' | translate }}
            </button>
          </div>
          @for (row of attributes; track $index) {
            <div class="grid grid-cols-2 gap-2">
              <input
                type="text"
                [(ngModel)]="row.key"
                [ngModelOptions]="{ standalone: true }"
                [placeholder]="'create.attrKey' | translate"
                class="rounded border border-stone-300 px-2.5 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
              />
              <input
                type="text"
                [(ngModel)]="row.value"
                [ngModelOptions]="{ standalone: true }"
                [placeholder]="'create.attrVal' | translate"
                class="rounded border border-stone-300 px-2.5 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
              />
            </div>
          }
        </div>

        <div class="space-y-2 border-t border-stone-100 pt-4">
          <label class="block text-xs font-semibold uppercase tracking-wider text-stone-600">
            {{ 'create.photos' | translate }}
          </label>
          <label class="flex cursor-pointer flex-col items-center justify-center rounded-lg border border-dashed border-stone-300 bg-stone-50 px-4 py-6 text-center text-sm text-stone-600 hover:border-stone-400">
            <span>{{ 'create.dropHint' | translate }}</span>
            <input type="file" multiple accept=".jpg,.jpeg,.png,.webp" (change)="onFilesSelected($event)" class="hidden" />
          </label>
          @if (previews().length > 0) {
            <div class="grid grid-cols-4 gap-3 pt-2">
              @for (src of previews(); track $index) {
                <img [src]="src" alt="Preview" class="aspect-square w-full rounded border border-stone-200 object-cover" />
              }
            </div>
          }
        </div>

        <div class="flex items-center justify-end gap-3 border-t border-stone-100 pt-4">
          <a routerLink="/catalog" class="rounded border border-stone-300 px-4 py-2 text-sm font-semibold text-stone-800 hover:bg-stone-100">
            {{ 'create.cancel' | translate }}
          </a>
          <button
            type="submit"
            [disabled]="form.invalid || submitting()"
            class="rounded bg-emerald-800 px-5 py-2 text-sm font-semibold text-white hover:bg-emerald-900 disabled:opacity-50"
          >
            {{ 'create.publish' | translate }}
          </button>
        </div>
      </form>
    </div>
  `
})
export class CreateLotComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(I18nService);

  readonly categories = signal<CategoryDto[]>([]);
  readonly previews = signal<string[]>([]);
  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  selectedFiles: File[] = [];
  attributes: { key: string; value: string }[] = [{ key: '', value: '' }];

  readonly form = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(200)]],
    description: ['', [Validators.required, Validators.minLength(10)]],
    categoryId: ['', [Validators.required]],
    itemCondition: ['LikeNew', [Validators.required]],
    startPrice: [100, [Validators.required, Validators.min(1)]],
    bidStep: [10, [Validators.required, Validators.min(1)]],
    reservePrice: [null as number | null],
    buyNowPrice: [null as number | null],
    durationHours: [24, [Validators.required]],
    softCloseEnabled: [true]
  });

  ngOnInit(): void {
    this.api.getCategories().subscribe((cats) => {
      this.categories.set(cats);
      if (cats.length > 0 && !this.form.controls.categoryId.value) {
        this.form.controls.categoryId.setValue(cats[0].id);
      }
    });
  }

  addAttributeRow(): void {
    this.attributes.push({ key: '', value: '' });
  }

  onFilesSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []);
    this.selectedFiles = files;
    this.previews.set(files.map((f) => URL.createObjectURL(f)));
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) return;
    this.submitting.set(true);
    this.errorMessage.set(null);

    const val = this.form.getRawValue();
    const endsAt = new Date(Date.now() + val.durationHours * 3600 * 1000).toISOString();
    const attrs: Record<string, string> = {};
    for (const row of this.attributes) {
      if (row.key.trim() && row.value.trim()) {
        attrs[row.key.trim()] = row.value.trim();
      }
    }

    this.api
      .createLot({
        title: val.title,
        description: val.description,
        categoryId: val.categoryId,
        itemCondition: val.itemCondition,
        attributes: Object.keys(attrs).length > 0 ? attrs : null,
        startPrice: val.startPrice,
        bidStep: val.bidStep,
        reservePrice: val.reservePrice,
        buyNowPrice: val.buyNowPrice,
        startsAt: null,
        endsAt,
        softCloseEnabled: val.softCloseEnabled
      })
      .pipe(
        switchMap((created) =>
          this.selectedFiles.length > 0
            ? this.api.uploadLotImages(created.id, this.selectedFiles).pipe(switchMap(() => of(created)))
            : of(created)
        )
      )
      .subscribe({
        next: (created) => {
          this.toast.show(this.i18n.t('toast.lotPublished'), 'success');
          void this.router.navigate(['/lots', created.id]);
        },
        error: (err: HttpErrorResponse) => {
          const problem = err.error as ApiProblemDetails | undefined;
          this.errorMessage.set(problem?.detail || this.i18n.t('common.errorGeneric'));
          this.submitting.set(false);
        }
      });
  }
}
