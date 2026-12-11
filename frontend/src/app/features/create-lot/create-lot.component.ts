import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { of, switchMap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiProblemDetails, CategoryDto, LotImageDto } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { ToastService } from '../../core/services/toast.service';
import {
  applyServerValidationErrors,
  lotPricingAndScheduleValidator,
  maxDecimalPlacesValidator,
  resolveValidationMessage,
  trimmedMaxLength,
  trimmedMinLength,
  trimmedRequired
} from '../../core/validation/form-validators';
import { FieldErrorComponent } from '../../shared/field-error/field-error.component';

const ALLOWED_IMAGE_EXTENSION_REGEX = /\.(jpe?g|png|webp)$/i;
const ALLOWED_IMAGE_MIME_TYPES = new Set(['image/jpeg', 'image/png', 'image/webp']);
const MAX_IMAGE_FILE_BYTES = 5 * 1024 * 1024;
const MAX_TOTAL_UPLOAD_BYTES = 25 * 1024 * 1024;
const MAX_IMAGES_PER_LOT = 10;
const MAX_ATTRIBUTES = 20;
const MAX_ATTRIBUTE_KEY_LENGTH = 60;
const MAX_ATTRIBUTE_VALUE_LENGTH = 300;

@Component({
  selector: 'app-create-lot',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, FormsModule, RouterLink, TranslatePipe, FieldErrorComponent],
  template: `
    <div class="mx-auto max-w-3xl px-4 py-10 sm:px-6">
      <div class="mb-6 border-b border-[#E5E0D8] pb-4">
        <h1 class="font-display text-3xl font-medium text-[#171614]">
          {{ (isEditMode() ? 'create.editTitle' : 'create.title') | translate }}
        </h1>
        <p class="mt-1 text-sm text-[#6B655D]">{{ 'create.subtitle' | translate }}</p>
      </div>

      @if (errorMessage()) {
        <div class="mb-4 rounded-sm border border-[#9A3412]/30 bg-[#FEF2F2] px-4 py-3 text-sm text-[#9A3412]">
          {{ errorMessage() }}
        </div>
      }

      <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-6 rounded-sm border border-[#E5E0D8] bg-white p-6">
        <div>
          <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
            {{ 'create.lotTitle' | translate }}
          </label>
          <input
            type="text"
            formControlName="title"
            class="w-full rounded border border-stone-300 px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
          />
          <app-field-error [control]="form.controls.title" />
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
          <app-field-error [control]="form.controls.description" />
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
            <app-field-error [control]="form.controls.categoryId" />
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.condition' | translate }}
            </label>
            <select
              formControlName="itemCondition"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
            >
              @for (cond of conditions; track cond) {
                <option [value]="cond">{{ ('condition.' + cond) | translate }}</option>
              }
            </select>
            <app-field-error [control]="form.controls.itemCondition" />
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
            <app-field-error [control]="form.controls.startPrice" />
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
            <app-field-error [control]="form.controls.bidStep" />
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
            <app-field-error [control]="form.controls.reservePrice" />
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
            <app-field-error [control]="form.controls.buyNowPrice" />
          </div>
        </div>

        <div class="grid gap-4 sm:grid-cols-2">
          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.startsAt' | translate }}
            </label>
            <input
              type="datetime-local"
              formControlName="startsAtLocal"
              class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm focus:border-emerald-800 focus:outline-none"
            />
            <app-field-error [control]="form.controls.startsAtLocal" />
          </div>

          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.duration' | translate }}
            </label>
            <select
              formControlName="durationHours"
              class="w-full rounded border border-stone-300 bg-white px-3 py-2 text-sm focus:border-emerald-800 focus:outline-none"
            >
              @for (hours of durationOptions; track hours) {
                <option [ngValue]="hours">{{ ('duration.' + hours) | translate }}</option>
              }
            </select>
            <app-field-error [control]="form.controls.durationHours" />
          </div>
        </div>

        <div class="grid gap-4 sm:grid-cols-2 sm:items-end">
          <div>
            <label class="mb-1 block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.endsAt' | translate }}
            </label>
            <input
              type="datetime-local"
              formControlName="endsAtLocal"
              class="w-full rounded border border-stone-300 px-3 py-2 font-mono text-sm focus:border-emerald-800 focus:outline-none"
            />
            <app-field-error [control]="form.controls.endsAtLocal" />
          </div>

          <label class="flex items-center gap-2 pb-2 text-sm text-stone-800">
            <input type="checkbox" formControlName="softCloseEnabled" class="accent-emerald-800" />
            {{ 'create.softClose' | translate }}
          </label>
        </div>

        @if (formGroupErrors().length > 0) {
          <div class="rounded-sm border border-[#9A3412]/30 bg-[#FEF2F2] px-3 py-2 text-xs text-[#991B1B]" role="alert">
            @for (err of formGroupErrors(); track err) {
              <p>{{ err }}</p>
            }
          </div>
        }

        <div class="space-y-2 border-t border-stone-100 pt-4">
          <div class="flex items-center justify-between">
            <span class="text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.attributes' | translate }}
            </span>
            <button type="button" (click)="addAttributeRow()" class="text-xs font-semibold text-emerald-800 hover:underline">
              {{ 'create.addAttr' | translate }}
            </button>
          </div>
          @for (row of attributes; track $index; let idx = $index) {
            <div class="flex items-center gap-2">
              <div class="grid flex-1 grid-cols-2 gap-2">
                <input
                  type="text"
                  [(ngModel)]="row.key"
                  (ngModelChange)="onAttributeChange()"
                  [ngModelOptions]="{ standalone: true }"
                  [placeholder]="'create.attrKey' | translate"
                  class="rounded border border-stone-300 px-2.5 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
                />
                <input
                  type="text"
                  [(ngModel)]="row.value"
                  (ngModelChange)="onAttributeChange()"
                  [ngModelOptions]="{ standalone: true }"
                  [placeholder]="'create.attrVal' | translate"
                  class="rounded border border-stone-300 px-2.5 py-1.5 text-sm focus:border-emerald-800 focus:outline-none"
                />
              </div>
              <button
                type="button"
                (click)="removeAttributeRow(idx)"
                class="shrink-0 rounded border border-stone-300 px-2.5 py-1.5 text-xs font-semibold text-stone-600 hover:border-red-700 hover:text-red-700"
              >
                {{ 'create.removePhoto' | translate }}
              </button>
            </div>
          }
          @if (attributesError()) {
            <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ attributesError() }}</p>
          }
        </div>

        @if (existingImages().length > 0) {
          <div class="space-y-2 border-t border-stone-100 pt-4">
            <span class="block text-xs font-semibold uppercase tracking-wider text-stone-600">
              {{ 'create.existingPhotos' | translate }}
            </span>
            <div class="grid grid-cols-4 gap-3">
              @for (img of existingImages(); track img.id) {
                <div class="relative overflow-hidden rounded border border-stone-200">
                  <img [src]="imageUrl(img.url)" alt="Lot image" class="aspect-square w-full object-cover" />
                  <button
                    type="button"
                    (click)="removeExistingImage(img.id)"
                    class="absolute right-1 top-1 rounded bg-stone-950/80 px-2 py-0.5 text-[10px] font-semibold text-white hover:bg-red-700"
                  >
                    {{ 'create.removePhoto' | translate }}
                  </button>
                </div>
              }
            </div>
          </div>
        }

        <div class="space-y-2 border-t border-stone-100 pt-4">
          <label class="block text-xs font-semibold uppercase tracking-wider text-stone-600">
            {{ 'create.photos' | translate }}
          </label>
          <label
            (dragover)="onDragOver($event)"
            (dragleave)="isDragging.set(false)"
            (drop)="onDrop($event)"
            class="flex cursor-pointer flex-col items-center justify-center rounded-lg border border-dashed px-4 py-6 text-center text-sm transition-colors"
            [class]="isDragging()
              ? 'border-emerald-800 bg-emerald-50 text-emerald-900'
              : 'border-stone-300 bg-stone-50 text-stone-600 hover:border-stone-400'"
          >
            <span>{{ 'create.dropHint' | translate }}</span>
            <input type="file" multiple accept=".jpg,.jpeg,.png,.webp" (change)="onFilesSelected($event)" class="hidden" />
          </label>
          @if (uploadError()) {
            <p class="mt-1 text-xs text-[#991B1B]" role="alert">{{ uploadError() }}</p>
          }
          @if (previews().length > 0) {
            <div class="grid grid-cols-4 gap-3 pt-2">
              @for (src of previews(); track src; let idx = $index) {
                <div class="relative overflow-hidden rounded border border-stone-200">
                  <img [src]="src" alt="Preview" class="aspect-square w-full object-cover" />
                  <button
                    type="button"
                    (click)="removeSelectedFile(idx)"
                    class="absolute right-1 top-1 rounded bg-stone-950/80 px-2 py-0.5 text-[10px] font-semibold text-white hover:bg-red-700"
                  >
                    {{ 'create.removePhoto' | translate }}
                  </button>
                </div>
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
            [disabled]="form.invalid || !!attributesError() || !!uploadError() || submitting()"
            class="rounded-sm bg-[#14532D] px-5 py-2 text-sm font-semibold text-white transition-colors hover:bg-[#0F3D21] disabled:opacity-50"
          >
            {{ (isEditMode() ? 'create.saveChanges' : 'create.publish') | translate }}
          </button>
        </div>
      </form>
    </div>
  `
})
export class CreateLotComponent implements OnInit, OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(I18nService);

  readonly conditions = ['New', 'LikeNew', 'Used', 'Vintage', 'ForParts'];
  readonly durationOptions = [1, 3, 6, 12, 24, 72, 168, 336];

  readonly categories = signal<CategoryDto[]>([]);
  readonly existingImages = signal<LotImageDto[]>([]);
  readonly previews = signal<string[]>([]);
  readonly submitting = signal(false);
  readonly isDragging = signal(false);
  readonly isEditMode = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly attributesError = signal<string | null>(null);
  readonly uploadError = signal<string | null>(null);

  selectedFiles: File[] = [];
  attributes: { key: string; value: string }[] = [{ key: '', value: '' }];
  private savedLotId: string | null = null;

  readonly form = this.fb.nonNullable.group(
    {
      title: ['', [trimmedRequired, trimmedMinLength(3), trimmedMaxLength(200)]],
      description: ['', [trimmedRequired, trimmedMinLength(10), trimmedMaxLength(5000)]],
      categoryId: ['', [Validators.required]],
      itemCondition: ['LikeNew', [Validators.required]],
      startPrice: [
        100,
        [Validators.required, Validators.min(1), Validators.max(1_000_000_000), maxDecimalPlacesValidator(2)]
      ],
      bidStep: [
        10,
        [Validators.required, Validators.min(1), Validators.max(1_000_000_000), maxDecimalPlacesValidator(2)]
      ],
      reservePrice: [null as number | null, [Validators.max(1_000_000_000), maxDecimalPlacesValidator(2)]],
      buyNowPrice: [null as number | null, [Validators.max(1_000_000_000), maxDecimalPlacesValidator(2)]],
      startsAtLocal: [''],
      endsAtLocal: [''],
      durationHours: [24, [Validators.required]],
      softCloseEnabled: [true]
    },
    { validators: [lotPricingAndScheduleValidator] }
  );

  ngOnInit(): void {
    this.api.getCategories().subscribe((cats) => {
      this.categories.set(cats);
      if (cats.length > 0 && !this.form.controls.categoryId.value) {
        this.form.controls.categoryId.setValue(cats[0].id);
      }
    });

    const editId = this.route.snapshot.paramMap.get('id');
    if (editId) {
      this.isEditMode.set(true);
      this.savedLotId = editId;
      this.api.getLotById(editId, false).subscribe({
        next: (lot) => {
          this.existingImages.set(lot.images);
          const attrRows = Object.entries(lot.attributes ?? {}).map(([key, value]) => ({ key, value }));
          this.attributes = attrRows.length > 0 ? attrRows : [{ key: '', value: '' }];
          this.form.patchValue({
            title: lot.title,
            description: lot.description,
            categoryId: lot.categoryId,
            itemCondition: lot.itemCondition,
            startPrice: lot.startPrice,
            bidStep: lot.bidStep,
            reservePrice: null,
            buyNowPrice: lot.buyNowPrice ?? null,
            startsAtLocal: this.toLocalDateTimeInput(lot.startsAt),
            endsAtLocal: this.toLocalDateTimeInput(lot.endsAt),
            softCloseEnabled: lot.softCloseEnabled
          });
        },
        error: () => this.errorMessage.set(this.i18n.t('common.errorGeneric'))
      });
    }
  }

  ngOnDestroy(): void {
    this.revokePreviews();
  }

  addAttributeRow(): void {
    if (this.attributes.length >= MAX_ATTRIBUTES) {
      this.attributesError.set(this.i18n.t('validation.tooManyAttributes'));
      return;
    }
    this.attributes.push({ key: '', value: '' });
    this.validateAttributes();
  }

  removeAttributeRow(index: number): void {
    this.attributes.splice(index, 1);
    this.validateAttributes();
  }

  onAttributeChange(): void {
    this.validateAttributes();
  }

  formGroupErrors(): string[] {
    if (!this.form.errors || (!this.form.dirty && !this.form.touched)) {
      return [];
    }

    const mappedControls: Record<string, AbstractControl> = {
      reserveBelowStart: this.form.controls.reservePrice,
      buyNowBelowStart: this.form.controls.buyNowPrice,
      buyNowBelowReserve: this.form.controls.buyNowPrice,
      endsBeforeStart: this.form.controls.endsAtLocal,
      endsInPast: this.form.controls.endsAtLocal
    };

    const messages: string[] = [];
    for (const [key, val] of Object.entries(this.form.errors)) {
      const msg =
        key === 'server' && typeof val === 'string' && val.trim().length > 0
          ? val
          : (() => {
              const translated = this.i18n.t(`validation.${key}`);
              return translated !== `validation.${key}` ? translated : this.i18n.t('common.errorGeneric');
            })();

      const ctrl = mappedControls[key];
      if (
        ctrl &&
        (ctrl.dirty || ctrl.touched) &&
        resolveValidationMessage(ctrl, this.i18n) === msg
      ) {
        continue;
      }
      messages.push(msg);
    }

    return messages;
  }

  onFilesSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []);
    if (files.length > 0) {
      this.setSelectedFiles(files);
    }
    input.value = '';
  }

  removeSelectedFile(index: number): void {
    const currentPreviews = this.previews();
    if (currentPreviews[index]) {
      URL.revokeObjectURL(currentPreviews[index]);
    }
    this.selectedFiles = this.selectedFiles.filter((_, idx) => idx !== index);
    this.previews.set(currentPreviews.filter((_, idx) => idx !== index));
    this.uploadError.set(null);
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    this.isDragging.set(true);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.isDragging.set(false);
    const files = Array.from(event.dataTransfer?.files ?? []);
    if (files.length > 0) {
      this.setSelectedFiles(files);
    }
  }

  removeExistingImage(imageId: string): void {
    if (!this.savedLotId) return;
    this.api.deleteLotImage(this.savedLotId, imageId).subscribe({
      next: () => this.existingImages.update((imgs) => imgs.filter((i) => i.id !== imageId)),
      error: (err: HttpErrorResponse) => {
        const problem = err.error as ApiProblemDetails | undefined;
        this.toast.show(problem?.detail || this.i18n.t('common.errorGeneric'), 'error');
      }
    });
  }

  imageUrl(path: string): string {
    return path.startsWith('http') ? path : `${environment.uploadsBaseUrl}${path}`;
  }

  submit(): void {
    this.form.markAllAsTouched();
    const attrsValid = this.validateAttributes();
    if (this.form.invalid || !attrsValid || this.uploadError() || this.submitting()) return;
    this.submitting.set(true);
    this.errorMessage.set(null);

    const val = this.form.getRawValue();
    const startsAtIso = val.startsAtLocal ? new Date(val.startsAtLocal).toISOString() : null;
    const baseStartMs = startsAtIso ? Date.parse(startsAtIso) : Date.now();
    const endsAtIso = val.endsAtLocal
      ? new Date(val.endsAtLocal).toISOString()
      : new Date(baseStartMs + val.durationHours * 3600 * 1000).toISOString();

    const attrs: Record<string, string> = {};
    for (const row of this.attributes) {
      if (row.key.trim() && row.value.trim()) {
        attrs[row.key.trim()] = row.value.trim();
      }
    }

    const payload = {
      title: val.title,
      description: val.description,
      categoryId: val.categoryId,
      itemCondition: val.itemCondition,
      attributes: Object.keys(attrs).length > 0 ? attrs : null,
      startPrice: val.startPrice,
      bidStep: val.bidStep,
      reservePrice: val.reservePrice,
      buyNowPrice: val.buyNowPrice,
      startsAt: startsAtIso,
      endsAt: endsAtIso,
      softCloseEnabled: val.softCloseEnabled
    };

    const saveLot$ = this.savedLotId
      ? this.api.updateLot(this.savedLotId, payload)
      : this.api.createLot(payload);

    saveLot$
      .pipe(
        switchMap((lot) => {
          this.savedLotId = lot.id;
          return this.selectedFiles.length > 0
            ? this.api.uploadLotImages(lot.id, this.selectedFiles).pipe(switchMap(() => of(lot)))
            : of(lot);
        })
      )
      .subscribe({
        next: (lot) => {
          this.toast.show(
            this.i18n.t(this.isEditMode() ? 'toast.lotUpdated' : 'toast.lotPublished'),
            'success'
          );
          void this.router.navigate(['/lots', lot.id]);
        },
        error: (err: HttpErrorResponse) => {
          const serverMessage = applyServerValidationErrors(this.form, err);
          this.errorMessage.set(serverMessage || this.i18n.t('common.errorGeneric'));
          this.submitting.set(false);
        }
      });
  }

  private validateAttributes(): boolean {
    if (this.attributes.length > MAX_ATTRIBUTES) {
      this.attributesError.set(this.i18n.t('validation.tooManyAttributes'));
      return false;
    }

    const seenKeys = new Set<string>();
    for (const row of this.attributes) {
      const key = row.key.trim();
      const value = row.value.trim();

      if (key.length === 0 && value.length === 0) {
        continue;
      }

      if (
        key.length === 0 ||
        value.length === 0 ||
        key.length > MAX_ATTRIBUTE_KEY_LENGTH ||
        value.length > MAX_ATTRIBUTE_VALUE_LENGTH
      ) {
        this.attributesError.set(this.i18n.t('validation.invalidAttributes'));
        return false;
      }

      const normalizedKey = key.toLowerCase();
      if (seenKeys.has(normalizedKey)) {
        this.attributesError.set(this.i18n.t('validation.duplicateAttributeKey'));
        return false;
      }
      seenKeys.add(normalizedKey);
    }

    this.attributesError.set(null);
    return true;
  }

  private setSelectedFiles(files: File[]): void {
    if (this.existingImages().length + files.length > MAX_IMAGES_PER_LOT) {
      this.uploadError.set(this.i18n.t('validation.tooManyImages'));
      return;
    }

    let totalBytes = 0;
    for (const file of files) {
      const hasAllowedExt = ALLOWED_IMAGE_EXTENSION_REGEX.test(file.name);
      const hasAllowedMime =
        !file.type || ALLOWED_IMAGE_MIME_TYPES.has(file.type.toLowerCase());
      if (!hasAllowedExt || !hasAllowedMime) {
        this.uploadError.set(this.i18n.t('validation.invalidFileType'));
        return;
      }
      if (file.size > MAX_IMAGE_FILE_BYTES) {
        this.uploadError.set(this.i18n.t('validation.fileTooLarge'));
        return;
      }
      totalBytes += file.size;
    }

    if (totalBytes > MAX_TOTAL_UPLOAD_BYTES) {
      this.uploadError.set(this.i18n.t('validation.totalUploadTooLarge'));
      return;
    }

    this.uploadError.set(null);
    this.revokePreviews();
    this.selectedFiles = files;
    this.previews.set(files.map((f) => URL.createObjectURL(f)));
  }

  private revokePreviews(): void {
    for (const url of this.previews()) {
      URL.revokeObjectURL(url);
    }
  }

  private toLocalDateTimeInput(iso: string): string {
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return '';
    const offset = d.getTimezoneOffset() * 60000;
    return new Date(d.getTime() - offset).toISOString().slice(0, 16);
  }
}
