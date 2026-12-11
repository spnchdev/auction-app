import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { InvoiceDetailDto, InvoiceSummaryDto } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';
import { InvoicesComponent } from './invoices.component';

describe('InvoicesComponent', () => {
  const sampleInvoices: InvoiceSummaryDto[] = [
    {
      id: 'inv-1',
      invoiceNumber: 'INV-2026-0001',
      lotId: 'lot-1',
      lotTitle: 'Leica M3 Double Stroke',
      buyerId: 'buyer-1',
      sellerId: 'seller-1',
      role: 'Buyer',
      finalBidAmount: 1500,
      platformFee: 75,
      totalAmount: 1575,
      status: 'Unpaid',
      createdAt: '2026-12-10T10:00:00Z'
    },
    {
      id: 'inv-2',
      invoiceNumber: 'INV-2026-0002',
      lotId: 'lot-2',
      lotTitle: 'Omega Speedmaster',
      buyerId: 'buyer-1',
      sellerId: 'seller-1',
      role: 'Seller',
      finalBidAmount: 3200,
      platformFee: 160,
      totalAmount: 3360,
      status: 'PaidInEscrow',
      createdAt: '2026-12-10T11:00:00Z',
      paidAt: '2026-12-10T11:05:00Z'
    },
    {
      id: 'inv-3',
      invoiceNumber: 'INV-2026-0003',
      lotId: 'lot-3',
      lotTitle: 'Gold Signet Ring',
      buyerId: 'buyer-1',
      sellerId: 'seller-1',
      role: 'Buyer',
      finalBidAmount: 700,
      platformFee: 35,
      totalAmount: 735,
      status: 'Shipped',
      createdAt: '2026-12-10T09:00:00Z',
      paidAt: '2026-12-10T09:05:00Z'
    }
  ];

  const sampleDetail: InvoiceDetailDto = {
    ...sampleInvoices[1],
    shippingInstructions: 'Ship insured via Nova Poshta to Kyiv.',
    shipment: {
      id: 'ship-1',
      carrier: 'Nova Poshta',
      trackingNumber: 'NP-99887766',
      shippingInstructions: 'Ship insured via Nova Poshta to Kyiv.',
      shippedAt: '2026-12-10T12:00:00Z'
    },
    transactions: []
  };

  let apiSpy: jasmine.SpyObj<ApiService>;
  let authSpy: jasmine.SpyObj<AuthService>;
  let toastSpy: jasmine.SpyObj<ToastService>;

  beforeEach(async () => {
    localStorage.clear();
    apiSpy = jasmine.createSpyObj<ApiService>('ApiService', [
      'getInvoices',
      'getInvoiceById',
      'shipInvoice',
      'confirmDelivery'
    ]);
    apiSpy.getInvoices.and.returnValue(of(sampleInvoices));
    apiSpy.getInvoiceById.and.returnValue(of(sampleDetail));

    authSpy = jasmine.createSpyObj<AuthService>('AuthService', ['refreshProfile']);
    authSpy.refreshProfile.and.returnValue(of());

    toastSpy = jasmine.createSpyObj<ToastService>('ToastService', ['show']);

    await TestBed.configureTestingModule({
      imports: [InvoicesComponent],
      providers: [
        provideRouter([]),
        { provide: ApiService, useValue: apiSpy },
        { provide: AuthService, useValue: authSpy },
        { provide: ToastService, useValue: toastSpy }
      ]
    }).compileComponents();
  });

  it('renders Paid in Escrow badge with inline-block and whitespace-nowrap classes', () => {
    const fixture = TestBed.createComponent(InvoicesComponent);
    fixture.detectChanges();

    const badges = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('tbody span')
    ) as HTMLElement[];
    const escrowBadge = badges.find((el) => el.textContent?.includes('Paid in Escrow'));

    expect(escrowBadge).toBeDefined();
    expect(escrowBadge?.classList.contains('whitespace-nowrap')).toBeTrue();
    expect(escrowBadge?.classList.contains('inline-block')).toBeTrue();
  });

  it('renders role-appropriate actions and opens invoice details modal', () => {
    const fixture = TestBed.createComponent(InvoicesComponent);
    fixture.detectChanges();

    const host = fixture.nativeElement as HTMLElement;
    const text = host.textContent ?? '';
    expect(text).toContain('Pay Now');
    expect(text).toContain('Enter Shipping');
    expect(text).toContain('Confirm Delivery');

    const detailsButtons = Array.from(host.querySelectorAll('button')).filter((b) =>
      b.textContent?.includes('Details')
    );
    expect(detailsButtons.length).toBe(3);

    detailsButtons[1].click();
    fixture.detectChanges();

    expect(apiSpy.getInvoiceById).toHaveBeenCalledWith('inv-2');
    expect(host.textContent).toContain('NP-99887766');
    expect(host.textContent).toContain('Ship insured via Nova Poshta to Kyiv.');
  });

  it('validates shipment form, submits tracking number, and handles errors', () => {
    apiSpy.shipInvoice.and.returnValue(of(sampleDetail));
    const fixture = TestBed.createComponent(InvoicesComponent);
    const comp = fixture.componentInstance;
    fixture.detectChanges();

    comp.openShipModal('inv-2');
    comp.carrier = '';
    comp.trackingNumber = '!';
    comp.submitShipment('inv-2');
    expect(comp.carrierError()).not.toBeNull();
    expect(comp.trackingError()).not.toBeNull();
    expect(apiSpy.shipInvoice).not.toHaveBeenCalled();

    comp.carrier = 'Nova Poshta';
    comp.trackingNumber = 'UA20450981234';
    comp.submitShipment('inv-2');
    expect(apiSpy.shipInvoice).toHaveBeenCalledWith('inv-2', 'Nova Poshta', 'UA20450981234');
    expect(toastSpy.show).toHaveBeenCalled();
  });

  it('confirms delivery and handles API error on confirmation', () => {
    apiSpy.confirmDelivery.and.returnValue(of(sampleDetail));
    const fixture = TestBed.createComponent(InvoicesComponent);
    const comp = fixture.componentInstance;
    fixture.detectChanges();

    comp.confirmDelivery('inv-3');
    expect(apiSpy.confirmDelivery).toHaveBeenCalledWith('inv-3');
    expect(authSpy.refreshProfile).toHaveBeenCalled();

    apiSpy.confirmDelivery.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { detail: 'Already completed' } }))
    );
    comp.confirmDelivery('inv-3');
    expect(toastSpy.show).toHaveBeenCalledWith('Already completed', 'error');

    expect(comp.statusClass('Completed')).toContain('emerald');
    expect(comp.statusClass('Shipped')).toContain('amber');
    expect(comp.statusClass('Unpaid')).toContain('red');
  });
});
