import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { LotSummaryDto } from '../../core/models/api.models';
import { LotCardComponent } from './lot-card.component';

describe('LotCardComponent', () => {
  const sampleLot: LotSummaryDto = {
    id: 'abcd1234-0000-0000-0000-000000000001',
    categoryId: 'cat-1',
    categorySlug: 'electronics',
    categoryNameEn: 'Electronics & Cameras',
    categoryNameUk: 'Електроніка та камери',
    title: 'Leica M3 Double Stroke (1956)',
    itemCondition: 'Vintage',
    startPrice: 1450,
    currentPrice: 1550,
    bidStep: 50,
    minNextBid: 1600,
    buyNowPrice: 2600,
    status: 'Active',
    softCloseEnabled: true,
    bidsCount: 3,
    viewsCount: 24,
    popularityScore: 30,
    startsAt: '2026-12-10T10:00:00Z',
    endsAt: new Date(Date.now() + 3600_000).toISOString(),
    thumbnailUrl: '/uploads/lots/1/leica-m3.jpg'
  };

  let i18n: I18nService;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [LotCardComponent],
      providers: [provideRouter([])]
    }).compileComponents();
    i18n = TestBed.inject(I18nService);
  });

  it('renders LOT code with padded index, title, price, and thumbnail', () => {
    const fixture = TestBed.createComponent(LotCardComponent);
    fixture.componentRef.setInput('lot', sampleLot);
    fixture.componentRef.setInput('index', 1);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('LOT 001');
    expect(text).toContain('Electronics & Cameras');
    expect(text).toContain('Leica M3 Double Stroke (1956)');
    expect(text).toContain('$1,550.00');
    expect(text).toContain('3');

    const img = (fixture.nativeElement as HTMLElement).querySelector('img');
    expect(img).not.toBeNull();
    expect(img?.getAttribute('src')).toContain('/uploads/lots/1/leica-m3.jpg');
  });

  it('falls back to lot ID prefix when index is null and switches category language', () => {
    i18n.setLanguage('uk');
    const fixture = TestBed.createComponent(LotCardComponent);
    fixture.componentRef.setInput('lot', sampleLot);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('LOT ABCD');
    expect(text).toContain('Електроніка та камери');
  });
});
