import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AsciiDonut } from './ascii-donut';

describe('AsciiDonut', () => {
  let component: AsciiDonut;
  let fixture: ComponentFixture<AsciiDonut>;
  let pre: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AsciiDonut],
    }).compileComponents();

    fixture = TestBed.createComponent(AsciiDonut);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
    pre = (fixture.nativeElement as HTMLElement).querySelector('pre.donut')!;
  });

  afterEach(() => {
    // Any shatter overlay a test triggered is appended to document.body, outside the fixture.
    document.querySelectorAll('div[style*="z-index:60"]').forEach((el) => el.remove());
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('renders ascii frames into the <pre> element', () => {
    expect(pre).toBeTruthy();
    expect(pre.textContent?.trim().length).toBeGreaterThan(0);
  });

  it('stops the animation loop on destroy without throwing', () => {
    expect(() => fixture.destroy()).not.toThrow();
  });

  it('enters drag mode on pointerdown and switches the cursor', () => {
    pre.dispatchEvent(new PointerEvent('pointerdown', { clientX: 100, clientY: 100, pointerId: 1 }));

    expect((component as any).mode).toBe('drag');
    expect(pre.style.cursor).toBe('grabbing');
  });

  it('pointermove while dragging translates the element', () => {
    pre.dispatchEvent(new PointerEvent('pointerdown', { clientX: 100, clientY: 100, pointerId: 1 }));
    pre.dispatchEvent(new PointerEvent('pointermove', { clientX: 140, clientY: 130, pointerId: 1 }));

    expect((component as any).ox).toBe(40);
    expect((component as any).oy).toBe(30);
  });

  it('ignores pointermove when not dragging', () => {
    pre.dispatchEvent(new PointerEvent('pointermove', { clientX: 999, clientY: 999, pointerId: 1 }));

    expect((component as any).ox).toBe(0);
    expect((component as any).oy).toBe(0);
  });

  it('a slow release returns to spin mode, not fly', () => {
    const internal = component as any;
    pre.dispatchEvent(new PointerEvent('pointerdown', { clientX: 0, clientY: 0, pointerId: 1 }));
    // A single trail point at release time yields effectively zero velocity.
    pre.dispatchEvent(new PointerEvent('pointerup', { clientX: 1, clientY: 0, pointerId: 1 }));

    expect(internal.mode).toBe('spin');
  });

  it('a fast release enters fly mode with velocity derived from the pointer trail', () => {
    const internal = component as any;
    internal.mode = 'drag';
    internal.trail = [{ x: 0, y: 0, t: performance.now() - 50 }];

    internal.onPointerRelease({ clientX: 1000, clientY: 0 } as PointerEvent);

    expect(internal.mode).toBe('fly');
    expect(internal.vx).toBeGreaterThan(0);
  });

  it('shatter() hides the element, spawns fragments in an overlay, and schedules a respawn', () => {
    const internal = component as any;
    internal.shatter(200, 200, 1500);

    expect(internal.mode).toBe('gone');
    expect(pre.style.visibility).toBe('hidden');
    expect(internal.overlay).toBeTruthy();
    expect(document.body.contains(internal.overlay)).toBe(true);
    expect(internal.fragments.length).toBe(70);
  });

  it('respawns after the shatter delay elapses, restoring visibility and removing the overlay', () => {
    const internal = component as any;
    internal.shatter(200, 200, 1500);
    const overlay = internal.overlay;

    internal.stepShatter(0.016, internal.respawnAt + 1);

    expect(internal.mode).toBe('spin');
    expect(pre.style.visibility).toBe('visible');
    expect(internal.overlay).toBeNull();
    expect(document.body.contains(overlay)).toBe(false);
  });

  it('destroying the component while shattered still removes the overlay from the document', () => {
    const internal = component as any;
    internal.shatter(200, 200, 1500);
    const overlay = internal.overlay;

    fixture.destroy();

    expect(document.body.contains(overlay)).toBe(false);
  });
});
