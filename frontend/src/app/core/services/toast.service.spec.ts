import { TestBed, fakeAsync, tick } from '@angular/core/testing';
import { ToastService } from './toast.service';

describe('ToastService', () => {
  let service: ToastService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(ToastService);
  });

  it('adds toasts with incrementing unique IDs and supports manual dismiss', () => {
    service.show('First notice', 'info', 5000);
    service.show('Second notice', 'success', 5000);

    const current = service.toasts();
    expect(current.length).toBe(2);
    expect(current[0].id).not.toBe(current[1].id);
    expect(current[1].kind).toBe('success');

    service.dismiss(current[0].id);
    expect(service.toasts().length).toBe(1);
    expect(service.toasts()[0].text).toBe('Second notice');
  });

  it('automatically dismisses toast after durationMs', fakeAsync(() => {
    service.show('Auto dismiss', 'warning', 1500);
    expect(service.toasts().length).toBe(1);

    tick(1499);
    expect(service.toasts().length).toBe(1);

    tick(1);
    expect(service.toasts().length).toBe(0);
  }));
});
