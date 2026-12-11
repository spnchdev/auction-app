import { Injectable, signal } from '@angular/core';

export interface CountdownSnapshot {
  formatted: string;
  isUrgent: boolean;
  isExpired: boolean;
}

@Injectable({ providedIn: 'root' })
export class ClockSyncService {
  private readonly offsetMs = signal<number>(0);

  syncWithServerTime(serverTimeUtc: string | undefined | null): void {
    if (!serverTimeUtc) {
      return;
    }
    const serverMs = Date.parse(serverTimeUtc);
    if (!Number.isNaN(serverMs)) {
      this.offsetMs.set(serverMs - Date.now());
    }
  }

  getEstimatedServerNowMs(): number {
    return Date.now() + this.offsetMs();
  }

  formatRemaining(endsAtIso: string): CountdownSnapshot {
    const endMs = Date.parse(endsAtIso);
    const diffMs = endMs - this.getEstimatedServerNowMs();

    if (Number.isNaN(endMs) || diffMs <= 0) {
      return { formatted: '00:00:00', isUrgent: false, isExpired: true };
    }

    const totalSeconds = Math.floor(diffMs / 1000);
    const days = Math.floor(totalSeconds / 86400);
    const hours = Math.floor((totalSeconds % 86400) / 3600);
    const minutes = Math.floor((totalSeconds % 3600) / 60);
    const seconds = totalSeconds % 60;

    const pad = (n: number) => n.toString().padStart(2, '0');
    const timePart = `${pad(hours)}:${pad(minutes)}:${pad(seconds)}`;
    const formatted = days > 0 ? `${days}d ${timePart}` : timePart;

    return {
      formatted,
      isUrgent: diffMs < 5 * 60 * 1000,
      isExpired: false
    };
  }
}
