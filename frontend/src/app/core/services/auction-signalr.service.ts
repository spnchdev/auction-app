import { Injectable, effect, inject, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { I18nService } from '../i18n/i18n.service';
import {
  AuctionEndedSignalREvent,
  AuctionExtendedSignalREvent,
  BidPlacedSignalREvent,
  InvoiceCreatedSignalREvent,
  OutbidSignalREvent
} from '../models/api.models';
import { AuthService } from './auth.service';
import { ClockSyncService } from './clock-sync.service';
import { ToastService } from './toast.service';

@Injectable({ providedIn: 'root' })
export class AuctionSignalRService {
  private readonly auth = inject(AuthService);
  private readonly clock = inject(ClockSyncService);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(I18nService);

  private hub: signalR.HubConnection | null = null;
  private activeLotId: string | null = null;
  private resyncCallback: (() => void) | null = null;
  private lastSessionVersion = 0;

  readonly connected = signal(false);
  readonly bidPlaced$ = new Subject<BidPlacedSignalREvent>();
  readonly auctionExtended$ = new Subject<AuctionExtendedSignalREvent>();
  readonly auctionEnded$ = new Subject<AuctionEndedSignalREvent>();

  constructor() {
    effect(() => {
      const version = this.auth.sessionVersion();
      if (version !== this.lastSessionVersion) {
        this.lastSessionVersion = version;
        void this.reconnectWithCurrentAuth();
      }
    });
  }

  async ensureConnected(): Promise<void> {
    if (this.hub && this.hub.state === signalR.HubConnectionState.Connected) {
      return;
    }

    if (!this.hub) {
      this.hub = this.buildHubConnection();
    }

    if (this.hub.state === signalR.HubConnectionState.Disconnected) {
      try {
        await this.hub.start();
        this.connected.set(true);
      } catch {
        this.connected.set(false);
      }
    }
  }

  async reconnectWithCurrentAuth(): Promise<void> {
    if (this.hub) {
      try {
        await this.hub.stop();
      } catch {
        // Ignore stop errors when re-authenticating.
      }
      this.hub = null;
      this.connected.set(false);
    }

    if (this.auth.isAuthenticated() || this.activeLotId) {
      await this.ensureConnected();
      const currentHub = this.hub as signalR.HubConnection | null;
      if (this.activeLotId && currentHub?.state === signalR.HubConnectionState.Connected) {
        await currentHub.invoke('JoinLotGroup', this.activeLotId);
        this.resyncCallback?.();
      }
    }
  }

  async joinLot(lotId: string, onResync: () => void): Promise<void> {
    this.activeLotId = lotId;
    this.resyncCallback = onResync;
    await this.ensureConnected();
    if (this.hub?.state === signalR.HubConnectionState.Connected) {
      await this.hub.invoke('JoinLotGroup', lotId);
    }
  }

  async leaveLot(lotId: string): Promise<void> {
    if (this.activeLotId === lotId) {
      this.activeLotId = null;
      this.resyncCallback = null;
    }
    if (this.hub?.state === signalR.HubConnectionState.Connected) {
      await this.hub.invoke('LeaveLotGroup', lotId);
    }
  }

  private buildHubConnection(): signalR.HubConnection {
    const hub = new signalR.HubConnectionBuilder()
      .withUrl(environment.hubUrl, {
        accessTokenFactory: () => this.auth.getToken() ?? ''
      })
      .withAutomaticReconnect()
      .build();

    hub.on('BidPlaced', (evt: BidPlacedSignalREvent) => {
      this.clock.syncWithServerTime(evt.serverTimeUtc);
      this.bidPlaced$.next(evt);
    });

    hub.on('AuctionExtended', (evt: AuctionExtendedSignalREvent) => {
      this.clock.syncWithServerTime(evt.serverTimeUtc);
      this.auctionExtended$.next(evt);
    });

    hub.on('AuctionEnded', (evt: AuctionEndedSignalREvent) => {
      this.auctionEnded$.next(evt);
      this.toast.show(
        this.i18n.t('toast.auctionEnded', { status: this.i18n.t(`status.${evt.status}`) }),
        'info'
      );
    });

    hub.on('OutbidNotification', (evt: OutbidSignalREvent) => {
      this.toast.show(
        this.i18n.t('toast.outbid', { title: evt.lotTitle, price: `$${evt.newPrice.toFixed(2)}` }),
        'warning'
      );
      if (this.auth.isAuthenticated()) {
        this.auth.refreshProfile().subscribe();
      }
    });

    hub.on('InvoiceCreated', (evt: InvoiceCreatedSignalREvent) => {
      this.toast.show(
        this.i18n.t('toast.invoiceCreated', {
          title: evt.lotTitle,
          total: `$${evt.totalAmount.toFixed(2)}`
        }),
        'success',
        7000
      );
    });

    hub.onreconnected(async () => {
      this.connected.set(true);
      if (this.activeLotId) {
        await hub.invoke('JoinLotGroup', this.activeLotId);
        this.resyncCallback?.();
      }
    });

    hub.onclose(() => this.connected.set(false));
    return hub;
  }
}
