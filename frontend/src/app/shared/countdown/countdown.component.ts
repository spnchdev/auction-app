import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject, input, signal } from '@angular/core';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ClockSyncService, CountdownSnapshot } from '../../core/services/clock-sync.service';

@Component({
  selector: 'app-countdown',
  standalone: true,
  imports: [CommonModule, TranslatePipe],
  template: `
    @if (snapshot().isExpired) {
      <span class="inline-flex items-center rounded border border-stone-200 bg-stone-100 px-2 py-0.5 font-mono text-xs font-medium text-stone-600 tabular-nums">
        {{ 'lot.ended' | translate }}
      </span>
    } @else {
      <span
        class="inline-flex items-center gap-1.5 rounded border px-2 py-0.5 font-mono text-xs font-semibold tabular-nums"
        [class]="snapshot().isUrgent
          ? 'border-amber-200 bg-amber-50 text-amber-900'
          : 'border-stone-200 bg-stone-100 text-stone-800'"
      >
        @if (snapshot().isUrgent) {
          <span class="h-1.5 w-1.5 rounded-full bg-amber-600"></span>
        }
        {{ snapshot().formatted }}
      </span>
    }
  `
})
export class CountdownComponent implements OnInit, OnDestroy {
  private readonly clock = inject(ClockSyncService);
  private timerId: ReturnType<typeof setInterval> | null = null;

  readonly endsAt = input.required<string>();
  readonly snapshot = signal<CountdownSnapshot>({
    formatted: '--:--:--',
    isUrgent: false,
    isExpired: false
  });

  ngOnInit(): void {
    this.tick();
    this.timerId = setInterval(() => this.tick(), 1000);
  }

  ngOnDestroy(): void {
    if (this.timerId !== null) {
      clearInterval(this.timerId);
    }
  }

  private tick(): void {
    this.snapshot.set(this.clock.formatRemaining(this.endsAt()));
  }
}
