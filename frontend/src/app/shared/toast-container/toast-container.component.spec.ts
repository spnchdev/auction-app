import { TestBed } from '@angular/core/testing';
import { ToastService } from '../../core/services/toast.service';
import { ToastContainerComponent } from './toast-container.component';

describe('ToastContainerComponent', () => {
  let toastService: ToastService;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ToastContainerComponent]
    }).compileComponents();

    toastService = TestBed.inject(ToastService);
  });

  it('renders active toasts with kind-specific styling and dismisses on click', () => {
    const fixture = TestBed.createComponent(ToastContainerComponent);
    toastService.show('Bid placed', 'success', 0);
    toastService.show('Timer extended', 'warning', 0);
    toastService.show('Insufficient funds', 'error', 0);
    toastService.show('Auction synced', 'info', 0);
    fixture.detectChanges();

    const host = fixture.nativeElement as HTMLElement;
    expect(host.textContent).toContain('Bid placed');
    expect(host.textContent).toContain('Timer extended');
    expect(host.textContent).toContain('Insufficient funds');
    expect(host.textContent).toContain('Auction synced');

    const comp = fixture.componentInstance;
    expect(comp.toastClass('success')).toContain('emerald');
    expect(comp.toastClass('warning')).toContain('amber');
    expect(comp.toastClass('error')).toContain('red');
    expect(comp.toastClass('info')).toContain('stone');

    const dismissBtn = host.querySelector('button') as HTMLButtonElement;
    dismissBtn.click();
    fixture.detectChanges();

    expect(toastService.toasts().length).toBe(3);
  });
});
