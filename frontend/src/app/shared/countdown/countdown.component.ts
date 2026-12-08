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
      <span class="font-mono text-xs font-medium text-[#6B655D] tabular-nums">
        {{ 'lot.ended' | translate }}
      </span>
    } @else {
      <span
        class="inline-flex items-center gap-1.5 font-mono text-xs font-medium tabular-nums"
        [class]="snapshot().isUrgent ? 'text-[#9A3412] font-semibold' : 'text-[#6B655D]'"
      >
        @if (snapshot().isUrgent) {
          <span class="h-1.5 w-1.5 rounded-full bg-[#9A3412]"></span>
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
