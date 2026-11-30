export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  serverTimeUtc: string;
}

export interface ApiProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  currentPrice?: number;
  minNextBid?: number;
  errors?: Record<string, string[]>;
}

export interface AuthUser {
  id: string;
  email: string;
  fullName: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  user: AuthUser;
}

export interface ProfileDto {
  id: string;
  email: string;
  fullName: string;
  phone?: string | null;
  balance: number;
  heldBalance: number;
}

export interface WalletBalanceDto {
  balance: number;
  heldBalance: number;
}

export interface WalletTransactionDto {
  id: string;
  lotId?: string | null;
  type: string;
  amount: number;
  description: string;
  createdAt: string;
}

export interface CategoryDto {
  id: string;
  slug: string;
  nameEn: string;
  nameUk: string;
}

export interface LotImageDto {
  id: string;
  url: string;
  contentType: string;
  sizeBytes: number;
  sortOrder: number;
}

export interface LotSummaryDto {
  id: string;
  categoryId: string;
  categorySlug: string;
  categoryNameEn: string;
  categoryNameUk: string;
  title: string;
  itemCondition: string;
  startPrice: number;
  currentPrice: number;
  bidStep: number;
  minNextBid: number;
  buyNowPrice?: number | null;
  status: string;
  softCloseEnabled: boolean;
  bidsCount: number;
  viewsCount: number;
  popularityScore: number;
  startsAt: string;
  endsAt: string;
  thumbnailUrl?: string | null;
}

export interface LotDetailDto extends LotSummaryDto {
  sellerId: string;
  currentWinnerId?: string | null;
  description: string;
  attributes: Record<string, string>;
  hasReservePrice: boolean;
  reserveMet: boolean;
  createdAt: string;
  serverTimeUtc: string;
  images: LotImageDto[];
}

export interface HotLotsResponse {
  items: LotSummaryDto[];
  serverTimeUtc: string;
}

export interface CreateLotRequest {
  title: string;
  description: string;
  categoryId: string;
  itemCondition: string;
  attributes?: Record<string, string> | null;
  startPrice: number;
  bidStep: number;
  reservePrice?: number | null;
  buyNowPrice?: number | null;
  startsAt?: string | null;
  endsAt: string;
  softCloseEnabled: boolean;
}

export interface PlaceBidResponse {
  bidId: string;
  lotId: string;
  currentPrice: number;
  currentWinnerId: string;
  endsAt: string;
  extended: boolean;
  bidsCount: number;
}

export interface PlaceProxyBidResponse {
  proxyBidId: string;
  lotId: string;
  maxAmount: number;
  currentPrice: number;
  isLeading: boolean;
  endsAt: string;
  extended: boolean;
}

export interface BuyNowResponse {
  lotId: string;
  status: string;
  finalPrice: number;
  invoiceId?: string | null;
}

export interface BidHistoryItemDto {
  id: string;
  maskedBidder: string;
  amount: number;
  isAutoBid: boolean;
  createdAt: string;
}

export interface ActiveBidSummaryDto {
  lotId: string;
  lotTitle: string;
  myHighestBid: number;
  myProxyMax?: number | null;
  currentPrice: number;
  endsAt: string;
  status: 'Winning' | 'Outbid';
}

export interface InvoiceSummaryDto {
  id: string;
  invoiceNumber: string;
  lotId: string;
  lotTitle: string;
  buyerId: string;
  sellerId: string;
  role: 'Buyer' | 'Seller';
  finalBidAmount: number;
  platformFee: number;
  totalAmount: number;
  status: 'Unpaid' | 'PaidInEscrow' | 'Shipped' | 'Completed' | 'Cancelled';
  createdAt: string;
  paidAt?: string | null;
  completedAt?: string | null;
}

export interface ShipmentDto {
  id: string;
  carrier: string;
  trackingNumber: string;
  shippingInstructions: string;
  shippedAt: string;
  deliveredAt?: string | null;
}

export interface PaymentTransactionDto {
  id: string;
  gatewayToken: string;
  externalTransactionId?: string | null;
  amount: number;
  status: string;
  failureReason?: string | null;
  createdAt: string;
}

export interface InvoiceDetailDto extends InvoiceSummaryDto {
  shippingInstructions: string;
  shipment?: ShipmentDto | null;
  transactions: PaymentTransactionDto[];
}

export interface PayInvoiceRequest {
  cardholderName: string;
  email: string;
  cardNumber: string;
  expiry: string;
  cvv: string;
}

export interface PayInvoiceResponse {
  invoiceId: string;
  status: string;
  externalTransactionId: string;
}

export interface BidPlacedSignalREvent {
  lotId: string;
  currentPrice: number;
  minNextBid: number;
  bidsCount: number;
  maskedBidder: string;
  isAutoBid: boolean;
  endsAt: string;
  extended: boolean;
  serverTimeUtc: string;
}

export interface AuctionExtendedSignalREvent {
  lotId: string;
  newEndsAt: string;
  serverTimeUtc: string;
}

export interface AuctionEndedSignalREvent {
  lotId: string;
  status: 'Sold' | 'Unsold';
  finalPrice?: number | null;
  winnerMasked?: string | null;
}

export interface OutbidSignalREvent {
  lotId: string;
  lotTitle: string;
  newPrice: number;
  serverTimeUtc: string;
}

export interface InvoiceCreatedSignalREvent {
  invoiceId: string;
  lotId: string;
  lotTitle: string;
  totalAmount: number;
}
