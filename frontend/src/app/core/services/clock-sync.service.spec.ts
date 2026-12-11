import { TestBed } from '@angular/core/testing';
import { ClockSyncService } from './clock-sync.service';

describe('ClockSyncService', () => {
  let service: ClockSyncService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(ClockSyncService);
    jasmine.clock().install();
    jasmine.clock().mockDate(new Date('2026-12-10T12:00:00.000Z'));
  });

  afterEach(() => {
    jasmine.clock().uninstall();
  });

  it('formats remaining HH:MM:SS and marks < 5m as urgent', () => {
    const endsAt = new Date('2026-12-10T12:04:30.000Z').toISOString();
    const snap = service.formatRemaining(endsAt);

    expect(snap).toEqual({
      formatted: '00:04:30',
      isUrgent: true,
      isExpired: false
    });
  });

  it('formats multi-day durations as Xd HH:MM:SS without urgency', () => {
    const endsAt = new Date('2026-12-12T14:05:09.000Z').toISOString();
    const snap = service.formatRemaining(endsAt);

    expect(snap).toEqual({
      formatted: '2d 02:05:09',
      isUrgent: false,
      isExpired: false
    });
  });

  it('returns expired snapshot for past or invalid dates', () => {
    expect(service.formatRemaining('2026-12-10T11:59:59.000Z')).toEqual({
      formatted: '00:00:00',
      isUrgent: false,
      isExpired: true
    });
    expect(service.formatRemaining('invalid-date')).toEqual({
      formatted: '00:00:00',
      isUrgent: false,
      isExpired: true
    });
  });

  it('adjusts countdown calculations using server clock offset', () => {
    // Server is 10 seconds ahead of local clock
    service.syncWithServerTime('2026-12-10T12:00:10.000Z');
    const endsAt = '2026-12-10T12:01:10.000Z';

    const snap = service.formatRemaining(endsAt);
    expect(snap.formatted).toBe('00:01:00');
    expect(snap.isUrgent).toBeTrue();
  });
});
