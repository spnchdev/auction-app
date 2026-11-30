import { Component, OnInit, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuctionSignalRService } from './core/services/auction-signalr.service';
import { AuthService } from './core/services/auth.service';
import { NavbarComponent } from './shared/navbar/navbar.component';
import { ToastContainerComponent } from './shared/toast-container/toast-container.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, NavbarComponent, ToastContainerComponent],
  template: `
    <div class="min-h-screen bg-stone-50 text-stone-950">
      <app-navbar />
      <main>
        <router-outlet />
      </main>
      <app-toast-container />
    </div>
  `
})
export class AppComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly signalr = inject(AuctionSignalRService);

  ngOnInit(): void {
    if (this.auth.isAuthenticated()) {
      void this.signalr.ensureConnected();
    }
  }
}
