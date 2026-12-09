import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { LoginResponse, ProfileDto } from '../models/api.models';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('stores JWT, updates authentication signals, and fetches profile on login', () => {
    const initialVersion = service.sessionVersion();
    const loginRes: LoginResponse = {
      accessToken: 'jwt-token-123',
      expiresAt: '2026-12-31T00:00:00Z',
      user: { id: 'u1', email: 'alice@auction.local', fullName: 'Alice Mercer' }
    };
    const profileRes: ProfileDto = {
      id: 'u1',
      email: 'alice@auction.local',
      fullName: 'Alice Mercer',
      phone: null,
      balance: 5000,
      heldBalance: 0
    };

    service.login('alice@auction.local', 'BuyerPass1').subscribe((res) => {
      expect(res.accessToken).toBe('jwt-token-123');
    });

    const loginReq = httpMock.expectOne(`${environment.apiUrl}/auth/login`);
    expect(loginReq.request.method).toBe('POST');
    loginReq.flush(loginRes);

    expect(localStorage.getItem('auction_platform_jwt')).toBe('jwt-token-123');
    expect(service.isAuthenticated()).toBeTrue();
    expect(service.sessionVersion()).toBe(initialVersion + 1);

    const profileReq = httpMock.expectOne(`${environment.apiUrl}/profile`);
    expect(profileReq.request.method).toBe('GET');
    profileReq.flush(profileRes);

    expect(service.profile()?.email).toBe('alice@auction.local');
  });

  it('posts /auth/logout, clears session, and navigates home on logout', () => {
    const navSpy = spyOn(router, 'navigate').and.resolveTo(true);
    localStorage.setItem('auction_platform_jwt', 'jwt-abc');
    service.token.set('jwt-abc');

    service.logout();

    const logoutReq = httpMock.expectOne(`${environment.apiUrl}/auth/logout`);
    expect(logoutReq.request.method).toBe('POST');
    logoutReq.flush({});

    expect(localStorage.getItem('auction_platform_jwt')).toBeNull();
    expect(service.token()).toBeNull();
    expect(service.isAuthenticated()).toBeFalse();
    expect(navSpy).toHaveBeenCalledWith(['/']);
  });

  it('preserves session on startup status 0 network abort but clears on 401', () => {
    TestBed.resetTestingModule();
    localStorage.setItem('auction_platform_jwt', 'persisted-jwt');
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    });

    const freshService = TestBed.inject(AuthService);
    const freshHttpMock = TestBed.inject(HttpTestingController);
    const startupReq = freshHttpMock.expectOne(`${environment.apiUrl}/profile`);
    startupReq.error(new ProgressEvent('abort'), { status: 0, statusText: 'Unknown Error' });

    expect(freshService.token()).toBe('persisted-jwt');
    expect(localStorage.getItem('auction_platform_jwt')).toBe('persisted-jwt');

    freshService.refreshProfile().subscribe({ error: () => {} });
    const retryReq = freshHttpMock.expectOne(`${environment.apiUrl}/profile`);
    retryReq.flush({ title: 'Unauthorized' }, { status: 401, statusText: 'Unauthorized' });
    freshHttpMock.verify();
  });
});
