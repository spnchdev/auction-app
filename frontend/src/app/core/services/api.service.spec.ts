import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { ApiService } from './api.service';
import { ClockSyncService } from './clock-sync.service';

describe('ApiService', () => {
  let api: ApiService;
  let httpMock: HttpTestingController;
  let clockSpy: jasmine.SpyObj<ClockSyncService>;
  const base = environment.apiUrl;

  beforeEach(() => {
    clockSpy = jasmine.createSpyObj<ClockSyncService>('ClockSyncService', ['syncWithServerTime']);

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ClockSyncService, useValue: clockSpy }
      ]
    });

    api = TestBed.inject(ApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches categories, hot lots, and filtered catalog lots while syncing clock', () => {
    api.getCategories().subscribe();
    httpMock.expectOne(`${base}/categories`).flush([]);

    api.getHotLots(4).subscribe();
    const hotReq = httpMock.expectOne(`${base}/lots/hot?limit=4`);
    hotReq.flush({ items: [], serverTimeUtc: '2026-12-11T12:00:00Z' });
    expect(clockSpy.syncWithServerTime).toHaveBeenCalledWith('2026-12-11T12:00:00Z');

    api
      .queryLots({
        search: 'watch',
        categoryId: 'cat-1',
        status: 'Active',
        minPrice: 10,
        maxPrice: 500,
        sortBy: 'endingSoon',
        page: 2,
        pageSize: 6
      })
      .subscribe();
    const qReq = httpMock.expectOne(
      `${base}/lots?search=watch&categoryId=cat-1&status=Active&minPrice=10&maxPrice=500&sortBy=endingSoon&page=2&pageSize=6`
    );
    qReq.flush({ items: [], totalCount: 0, page: 2, pageSize: 6, serverTimeUtc: '2026-12-11T12:01:00Z' });
    expect(clockSpy.syncWithServerTime).toHaveBeenCalledWith('2026-12-11T12:01:00Z');
  });

  it('handles lot CRUD and image uploads', () => {
    const lotPayload = {
      title: 'Watch',
      description: 'Mechanical watch',
      categoryId: 'cat-1',
      itemCondition: 'Used',
      startPrice: 100,
      bidStep: 10,
      endsAt: '2026-12-12T12:00:00Z',
      softCloseEnabled: true
    };

    api.getLotById('lot-1', false).subscribe();
    httpMock.expectOne(`${base}/lots/lot-1?trackView=false`).flush({
      id: 'lot-1',
      serverTimeUtc: '2026-12-11T12:02:00Z'
    });

    api.createLot(lotPayload).subscribe();
    expect(httpMock.expectOne(`${base}/lots`).request.method).toBe('POST');

    api.updateLot('lot-1', lotPayload).subscribe();
    expect(httpMock.expectOne(`${base}/lots/lot-1`).request.method).toBe('PUT');

    api.deleteLot('lot-1').subscribe();
    expect(httpMock.expectOne(`${base}/lots/lot-1`).request.method).toBe('DELETE');

    const file = new File(['abc'], 'watch.jpg', { type: 'image/jpeg' });
    api.uploadLotImages('lot-1', [file]).subscribe();
    const upReq = httpMock.expectOne(`${base}/lots/lot-1/images`);
    expect(upReq.request.body instanceof FormData).toBeTrue();
    upReq.flush([]);

    api.deleteLotImage('lot-1', 'img-1').subscribe();
    expect(httpMock.expectOne(`${base}/lots/lot-1/images/img-1`).request.method).toBe('DELETE');
  });

  it('handles bidding, profile/wallet, and invoice escrow endpoints', () => {
    api.getBidHistory('lot-1', 10).subscribe();
    httpMock.expectOne(`${base}/lots/lot-1/bids?limit=10`).flush([]);

    api.placeBid('lot-1', 120).subscribe();
    expect(httpMock.expectOne(`${base}/lots/lot-1/bids`).request.body).toEqual({ amount: 120 });

    api.placeProxyBid('lot-1', 200).subscribe();
    expect(httpMock.expectOne(`${base}/lots/lot-1/proxy-bids`).request.body).toEqual({ maxAmount: 200 });

    api.buyNow('lot-1').subscribe();
    expect(httpMock.expectOne(`${base}/lots/lot-1/buy-now`).request.method).toBe('POST');

    api.updateProfile('Test User', '+380501234567').subscribe();
    expect(httpMock.expectOne(`${base}/profile`).request.method).toBe('PUT');

    api.changePassword('OldPass1', 'NewPass1').subscribe();
    expect(httpMock.expectOne(`${base}/profile/change-password`).request.method).toBe('POST');

    api.depositFunds(500).subscribe();
    expect(httpMock.expectOne(`${base}/profile/wallet/deposit`).request.body).toEqual({ amount: 500 });

    api.getWalletTransactions(1, 10).subscribe();
    httpMock.expectOne(`${base}/profile/wallet/transactions?page=1&pageSize=10`).flush({ items: [] });

    api.getActiveBids().subscribe();
    httpMock.expectOne(`${base}/profile/active-bids`).flush([]);

    api.getSellerLots(1, 10).subscribe();
    httpMock.expectOne(`${base}/profile/lots?page=1&pageSize=10`).flush({
      items: [],
      serverTimeUtc: '2026-12-11T12:03:00Z'
    });

    api.getInvoices().subscribe();
    httpMock.expectOne(`${base}/invoices`).flush([]);

    api.getInvoiceById('inv-1').subscribe();
    httpMock.expectOne(`${base}/invoices/inv-1`).flush({});

    api
      .payInvoice('inv-1', {
        cardholderName: 'Buyer',
        email: 'b@test.local',
        cardNumber: '4242',
        expiry: '12/28',
        cvv: '123'
      })
      .subscribe();
    expect(httpMock.expectOne(`${base}/invoices/inv-1/pay`).request.method).toBe('POST');

    api.shipInvoice('inv-1', 'Nova Poshta', 'UA123').subscribe();
    expect(httpMock.expectOne(`${base}/invoices/inv-1/ship`).request.body).toEqual({
      carrier: 'Nova Poshta',
      trackingNumber: 'UA123'
    });

    api.confirmDelivery('inv-1').subscribe();
    expect(httpMock.expectOne(`${base}/invoices/inv-1/confirm-delivery`).request.method).toBe('POST');
  });
});
