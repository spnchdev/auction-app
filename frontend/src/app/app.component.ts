import { Component, OnInit, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuctionSignalRService } from './core/services/auction-signalr.service';
import { AuthService } from './core/services/auth.service';
import { FooterComponent } from './shared/footer/footer.component';
import { NavbarComponent } from './shared/navbar/navbar.component';
import { ToastContainerComponent } from './shared/toast-container/toast-container.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, NavbarComponent, FooterComponent, ToastContainerComponent],
  template: `
    <div class="flex min-h-screen flex-col bg-[#F7F5F0] text-[#171614]">
      <app-navbar />
      <main class="flex-1">
        <router-outlet />
      </main>
      <app-footer />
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
