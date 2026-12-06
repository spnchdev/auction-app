import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { LoginComponent } from './features/auth/login.component';
import { RegisterComponent } from './features/auth/register.component';
import { CatalogComponent } from './features/catalog/catalog.component';
import { CreateLotComponent } from './features/create-lot/create-lot.component';
import { HomeComponent } from './features/home/home.component';
import { InvoicesComponent } from './features/invoices/invoices.component';
import { LotDetailsComponent } from './features/lot-details/lot-details.component';
import { PaymentComponent } from './features/payment/payment.component';
import { ProfileComponent } from './features/profile/profile.component';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'catalog', component: CatalogComponent },
  { path: 'lots/create', component: CreateLotComponent, canActivate: [authGuard] },
  { path: 'lots/:id/edit', component: CreateLotComponent, canActivate: [authGuard] },
  { path: 'lots/:id', component: LotDetailsComponent },
  { path: 'profile', component: ProfileComponent, canActivate: [authGuard] },
  { path: 'profile/invoices', component: InvoicesComponent, canActivate: [authGuard] },
  { path: 'invoices/:id/pay', component: PaymentComponent, canActivate: [authGuard] },
  { path: '**', redirectTo: '' }
];
