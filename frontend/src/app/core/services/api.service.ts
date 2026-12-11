import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ActiveBidSummaryDto,
  BidHistoryItemDto,
  BuyNowResponse,
  CategoryDto,
  CreateLotRequest,
  HotLotsResponse,
  InvoiceDetailDto,
  InvoiceSummaryDto,
  LotDetailDto,
  LotImageDto,
  LotSummaryDto,
  PagedResult,
  PayInvoiceRequest,
  PayInvoiceResponse,
  PlaceBidResponse,
  PlaceProxyBidResponse,
  ProfileDto,
  WalletBalanceDto,
  WalletTransactionDto
} from '../models/api.models';
import { ClockSyncService } from './clock-sync.service';

export interface LotQueryFilter {
  search?: string;
  categoryId?: string;
  status?: string;
  minPrice?: number | null;
  maxPrice?: number | null;
  sortBy?: string;
  page?: number;
  pageSize?: number;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly clock = inject(ClockSyncService);
  private readonly base = environment.apiUrl;

  getCategories(): Observable<CategoryDto[]> {
    return this.http.get<CategoryDto[]>(`${this.base}/categories`);
  }

  getHotLots(limit = 4): Observable<HotLotsResponse> {
    return this.http
      .get<HotLotsResponse>(`${this.base}/lots/hot`, { params: { limit } })
      .pipe(tap((res) => this.clock.syncWithServerTime(res.serverTimeUtc)));
  }

  queryLots(filter: LotQueryFilter): Observable<PagedResult<LotSummaryDto>> {
    let params = new HttpParams();
    if (filter.search) params = params.set('search', filter.search);
    if (filter.categoryId) params = params.set('categoryId', filter.categoryId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.minPrice != null) params = params.set('minPrice', filter.minPrice);
    if (filter.maxPrice != null) params = params.set('maxPrice', filter.maxPrice);
    if (filter.sortBy) params = params.set('sortBy', filter.sortBy);
    params = params.set('page', filter.page ?? 1);
    params = params.set('pageSize', filter.pageSize ?? 12);

    return this.http
      .get<PagedResult<LotSummaryDto>>(`${this.base}/lots`, { params })
      .pipe(tap((res) => this.clock.syncWithServerTime(res.serverTimeUtc)));
  }

  getLotById(id: string, trackView = true): Observable<LotDetailDto> {
    return this.http
      .get<LotDetailDto>(`${this.base}/lots/${id}`, { params: { trackView } })
      .pipe(tap((res) => this.clock.syncWithServerTime(res.serverTimeUtc)));
  }

  createLot(request: CreateLotRequest): Observable<LotDetailDto> {
    return this.http.post<LotDetailDto>(`${this.base}/lots`, request);
  }

  updateLot(id: string, request: CreateLotRequest): Observable<LotDetailDto> {
    return this.http.put<LotDetailDto>(`${this.base}/lots/${id}`, request);
  }

  deleteLot(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/lots/${id}`);
  }

  uploadLotImages(lotId: string, files: File[]): Observable<LotImageDto[]> {
    const form = new FormData();
    for (const file of files) {
      form.append('files', file, file.name);
    }
    return this.http.post<LotImageDto[]>(`${this.base}/lots/${lotId}/images`, form);
  }

  deleteLotImage(lotId: string, imageId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/lots/${lotId}/images/${imageId}`);
  }

  getBidHistory(lotId: string, limit = 20): Observable<BidHistoryItemDto[]> {
    return this.http.get<BidHistoryItemDto[]>(`${this.base}/lots/${lotId}/bids`, {
      params: { limit }
    });
  }

  placeBid(lotId: string, amount: number): Observable<PlaceBidResponse> {
    return this.http.post<PlaceBidResponse>(`${this.base}/lots/${lotId}/bids`, { amount });
  }

  placeProxyBid(lotId: string, maxAmount: number): Observable<PlaceProxyBidResponse> {
    return this.http.post<PlaceProxyBidResponse>(`${this.base}/lots/${lotId}/proxy-bids`, {
      maxAmount
    });
  }

  buyNow(lotId: string): Observable<BuyNowResponse> {
    return this.http.post<BuyNowResponse>(`${this.base}/lots/${lotId}/buy-now`, {});
  }

  updateProfile(fullName: string, phone?: string | null): Observable<ProfileDto> {
    return this.http.put<ProfileDto>(`${this.base}/profile`, { fullName, phone });
  }

  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http.post<void>(`${this.base}/profile/change-password`, {
      currentPassword,
      newPassword
    });
  }

  depositFunds(amount: number): Observable<WalletBalanceDto> {
    return this.http.post<WalletBalanceDto>(`${this.base}/profile/wallet/deposit`, { amount });
  }

  getWalletTransactions(page = 1, pageSize = 20): Observable<PagedResult<WalletTransactionDto>> {
    return this.http.get<PagedResult<WalletTransactionDto>>(
      `${this.base}/profile/wallet/transactions`,
      { params: { page, pageSize } }
    );
  }

  getActiveBids(): Observable<ActiveBidSummaryDto[]> {
    return this.http.get<ActiveBidSummaryDto[]>(`${this.base}/profile/active-bids`);
  }

  getSellerLots(page = 1, pageSize = 20): Observable<PagedResult<LotSummaryDto>> {
    return this.http
      .get<PagedResult<LotSummaryDto>>(`${this.base}/profile/lots`, { params: { page, pageSize } })
      .pipe(tap((res) => this.clock.syncWithServerTime(res.serverTimeUtc)));
  }

  getInvoices(): Observable<InvoiceSummaryDto[]> {
    return this.http.get<InvoiceSummaryDto[]>(`${this.base}/invoices`);
  }

  getInvoiceById(id: string): Observable<InvoiceDetailDto> {
    return this.http.get<InvoiceDetailDto>(`${this.base}/invoices/${id}`);
  }

  payInvoice(id: string, request: PayInvoiceRequest): Observable<PayInvoiceResponse> {
    return this.http.post<PayInvoiceResponse>(`${this.base}/invoices/${id}/pay`, request);
  }

  shipInvoice(id: string, carrier: string, trackingNumber: string): Observable<InvoiceDetailDto> {
    return this.http.post<InvoiceDetailDto>(`${this.base}/invoices/${id}/ship`, {
      carrier,
      trackingNumber
    });
  }

  confirmDelivery(id: string): Observable<InvoiceDetailDto> {
    return this.http.post<InvoiceDetailDto>(`${this.base}/invoices/${id}/confirm-delivery`, {});
  }
}
