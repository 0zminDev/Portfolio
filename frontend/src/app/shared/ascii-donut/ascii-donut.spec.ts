import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AsciiDonut } from './ascii-donut';

describe('AsciiDonut', () => {
  let component: AsciiDonut;
  let fixture: ComponentFixture<AsciiDonut>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AsciiDonut],
    }).compileComponents();

    fixture = TestBed.createComponent(AsciiDonut);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('renders ascii frames into the <pre> element', () => {
    const pre = (fixture.nativeElement as HTMLElement).querySelector('pre.donut');
    expect(pre).toBeTruthy();
    expect(pre?.textContent?.trim().length).toBeGreaterThan(0);
  });

  it('stops the animation loop on destroy without throwing', () => {
    expect(() => fixture.destroy()).not.toThrow();
  });
});
