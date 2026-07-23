import { AfterViewInit, Component, ElementRef, OnDestroy, PLATFORM_ID, ViewChild, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

const WIDTH = 60;
const HEIGHT = 30;
const CHARS = '.,-~:;=!*#$@';
const FLING_THRESHOLD = 250;
const SHATTER_SPEED = 1300;
const BOUNCE_DAMPING = 0.72;
const RESPAWN_DELAY_MS = 2100;
const FRAGMENT_COUNT = 70;

type Mode = 'spin' | 'drag' | 'fly' | 'gone';

interface TrailPoint {
  x: number;
  y: number;
  t: number;
}

interface Fragment {
  el: HTMLSpanElement;
  x: number;
  y: number;
  vx: number;
  vy: number;
}

/**
 * Rotating-torus ASCII-art renderer (the "donut.c" algorithm) with the
 * design's drag/fling/wall-bounce/shatter/respawn interaction. Runs
 * client-side only.
 */
@Component({
  selector: 'app-ascii-donut',
  imports: [],
  templateUrl: './ascii-donut.html',
  styleUrl: './ascii-donut.css',
})
export class AsciiDonut implements AfterViewInit, OnDestroy {
  @ViewChild('screen', { static: true }) private screenRef!: ElementRef<HTMLPreElement>;

  private readonly platformId = inject(PLATFORM_ID);

  private frameId: number | null = null;
  private angleA = 1;
  private angleB = 1;

  private mode: Mode = 'spin';
  private ox = 0;
  private oy = 0;
  private vx = 0;
  private vy = 0;
  private last: [number, number] | null = null;
  private trail: TrailPoint[] = [];
  private lastT = 0;
  private respawnAt = 0;
  private respawnPos: [number, number] = [0, 0];
  private overlay: HTMLDivElement | null = null;
  private fragments: Fragment[] | null = null;

  private readonly onPointerDown = (ev: PointerEvent): void => {
    if (this.mode === 'gone') {
      return;
    }
    ev.preventDefault();
    const el = this.screenRef.nativeElement;
    el.setPointerCapture?.(ev.pointerId);
    this.mode = 'drag';
    this.last = [ev.clientX, ev.clientY];
    this.trail = [{ x: ev.clientX, y: ev.clientY, t: performance.now() }];
    el.style.cursor = 'grabbing';
  };

  private readonly onPointerMove = (ev: PointerEvent): void => {
    if (this.mode !== 'drag' || !this.last) {
      return;
    }
    this.ox += ev.clientX - this.last[0];
    this.oy += ev.clientY - this.last[1];
    this.last = [ev.clientX, ev.clientY];
    this.trail.push({ x: ev.clientX, y: ev.clientY, t: performance.now() });
    if (this.trail.length > 8) {
      this.trail.shift();
    }
  };

  private readonly onPointerRelease = (ev: PointerEvent): void => {
    if (this.mode !== 'drag') {
      return;
    }
    const el = this.screenRef.nativeElement;
    el.style.cursor = 'grab';
    const now = performance.now();
    const old = this.trail.find((p) => now - p.t < 130) ?? this.trail[0];
    const dt = Math.max(16, now - old.t);
    this.vx = ((ev.clientX - old.x) / dt) * 1000;
    this.vy = ((ev.clientY - old.y) / dt) * 1000;
    this.mode = Math.hypot(this.vx, this.vy) > FLING_THRESHOLD ? 'fly' : 'spin';
  };

  ngAfterViewInit(): void {
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }

    const el = this.screenRef.nativeElement;
    el.style.cursor = 'grab';
    el.style.touchAction = 'none';
    el.style.position = 'relative';
    el.style.zIndex = '30';

    el.addEventListener('pointerdown', this.onPointerDown);
    el.addEventListener('pointermove', this.onPointerMove);
    el.addEventListener('pointerup', this.onPointerRelease);
    el.addEventListener('pointercancel', this.onPointerRelease);

    // Render the first frame immediately rather than waiting on the first
    // rAF tick, so there's no blank flash before the animation starts.
    this.lastT = performance.now();
    this.loop(this.lastT);
  }

  ngOnDestroy(): void {
    if (this.frameId !== null) {
      cancelAnimationFrame(this.frameId);
    }
    this.overlay?.remove();
  }

  private readonly loop = (t: number): void => {
    const el = this.screenRef.nativeElement;
    if (!el.isConnected) {
      this.overlay?.remove();
      return;
    }

    const dt = Math.min(0.04, (t - this.lastT) / 1000);
    this.lastT = t;

    if (this.mode === 'spin') {
      this.angleA += 0.025;
      this.angleB += 0.012;
    }

    if (this.mode === 'fly') {
      this.stepFly(dt, el);
    }

    if (this.mode === 'gone') {
      this.stepShatter(dt, t);
    }

    el.style.transform = `translate(${this.ox}px,${this.oy}px)`;
    if (this.mode !== 'gone') {
      this.render();
    }
    this.frameId = requestAnimationFrame(this.loop);
  };

  private stepFly(dt: number, el: HTMLElement): void {
    this.angleA += 0.055;
    this.angleB += 0.03;
    this.ox += this.vx * dt;
    this.oy += this.vy * dt;
    this.vx *= 0.999;
    this.vy *= 0.999;

    const r = el.getBoundingClientRect();
    const speed = Math.hypot(this.vx, this.vy);
    const hitX = (r.left < 0 && this.vx < 0) || (r.right > innerWidth && this.vx > 0);
    const hitY = (r.top < 0 && this.vy < 0) || (r.bottom > innerHeight && this.vy > 0);

    if (hitX || hitY) {
      if (speed > SHATTER_SPEED) {
        this.shatter(
          Math.max(60, Math.min(innerWidth - 60, (r.left + r.right) / 2)),
          Math.max(60, Math.min(innerHeight - 60, (r.top + r.bottom) / 2)),
          speed,
        );
      } else {
        if (hitX) {
          this.vx = -this.vx * BOUNCE_DAMPING;
        }
        if (hitY) {
          this.vy = -this.vy * BOUNCE_DAMPING;
        }
        if (r.left < 0) {
          this.ox -= r.left;
        }
        if (r.right > innerWidth) {
          this.ox -= r.right - innerWidth;
        }
        if (r.top < 0) {
          this.oy -= r.top;
        }
        if (r.bottom > innerHeight) {
          this.oy -= r.bottom - innerHeight;
        }
      }
    }

    if (this.mode === 'fly' && Math.hypot(this.vx, this.vy) < 60) {
      this.mode = 'spin';
    }
  }

  private shatter(cx: number, cy: number, speed: number): void {
    const el = this.screenRef.nativeElement;
    this.mode = 'gone';
    el.style.visibility = 'hidden';

    const overlay = document.createElement('div');
    overlay.style.cssText = 'position:fixed;inset:0;pointer-events:none;z-index:60;overflow:hidden';
    document.body.appendChild(overlay);
    this.overlay = overlay;

    this.fragments = Array.from({ length: FRAGMENT_COUNT }, () => {
      const span = document.createElement('span');
      span.textContent = CHARS[4 + (Math.floor(Math.random() * 8))];
      span.style.cssText = 'position:absolute;left:0;top:0;font:13px "IBM Plex Mono",monospace;color:#e8834a';
      overlay.appendChild(span);
      return {
        el: span,
        x: cx + (Math.random() - 0.5) * 200,
        y: cy + (Math.random() - 0.5) * 150,
        vx: -this.vx * 0.2 + (Math.random() - 0.5) * Math.min(900, speed * 0.6),
        vy: -this.vy * 0.1 - Math.random() * 350,
      };
    });

    this.respawnAt = performance.now() + RESPAWN_DELAY_MS;
    this.respawnPos = [cx, cy];
  }

  private stepShatter(dt: number, t: number): void {
    const el = this.screenRef.nativeElement;

    if (this.fragments) {
      for (const f of this.fragments) {
        f.vy += 2300 * dt;
        f.x += f.vx * dt;
        f.y += f.vy * dt;
        if (f.y > innerHeight - 16) {
          f.y = innerHeight - 16;
          f.vy = -f.vy * 0.35;
          f.vx *= 0.7;
          if (Math.abs(f.vy) < 50) {
            f.vy = 0;
            f.vx *= 0.9;
          }
        }
        f.el.style.transform = `translate(${f.x}px,${f.y}px)`;
      }
    }

    if (this.overlay && t > this.respawnAt - 500) {
      this.overlay.style.opacity = ((this.respawnAt - t) / 500).toFixed(2);
    }

    if (t > this.respawnAt) {
      this.overlay?.remove();
      this.overlay = null;
      this.fragments = null;

      const r0 = el.getBoundingClientRect();
      const tx = Math.max(r0.width / 2 + 8, Math.min(innerWidth - r0.width / 2 - 8, this.respawnPos[0]));
      const ty = Math.max(r0.height / 2 + 8, Math.min(innerHeight - r0.height / 2 - 8, this.respawnPos[1]));
      this.ox += tx - (r0.left + r0.width / 2);
      this.oy += ty - (r0.top + r0.height / 2);
      this.vx = 0;
      this.vy = 0;
      this.mode = 'spin';
      el.style.visibility = 'visible';
    }
  }

  private render(): void {
    const buffer = new Array<string>(WIDTH * HEIGHT).fill(' ');
    const depthBuffer = new Array<number>(WIDTH * HEIGHT).fill(0);

    const cosA = Math.cos(this.angleA);
    const sinA = Math.sin(this.angleA);
    const cosB = Math.cos(this.angleB);
    const sinB = Math.sin(this.angleB);

    for (let theta = 0; theta < 6.28; theta += 0.07) {
      const cosTheta = Math.sin(theta);
      const sinTheta = Math.cos(theta);

      for (let phi = 0; phi < 6.28; phi += 0.02) {
        const sinPhi = Math.sin(phi);
        const cosPhi = Math.cos(phi);
        const h = cosTheta + 2;
        const invDepth = 1 / (sinPhi * h * sinA + sinTheta * cosA + 5);
        const t = sinPhi * h * cosA - sinTheta * sinA;

        const x = Math.floor(WIDTH / 2 + 24 * invDepth * (cosPhi * h * cosB - t * sinB));
        const y = Math.floor(HEIGHT / 2 + 13 * invDepth * (cosPhi * h * sinB + t * cosB));
        const index = x + WIDTH * y;

        const luminance = Math.floor(
          8 * ((sinTheta * sinA - sinPhi * cosTheta * cosA) * cosB - sinPhi * cosTheta * sinA - sinTheta * cosA - cosPhi * cosTheta * sinB),
        );

        if (y >= 0 && y < HEIGHT && x >= 0 && x < WIDTH && invDepth > depthBuffer[index]) {
          depthBuffer[index] = invDepth;
          buffer[index] = CHARS[luminance > 0 ? luminance : 0];
        }
      }
    }

    let output = '';
    for (let i = 0; i < WIDTH * HEIGHT; i++) {
      output += buffer[i];
      if (i % WIDTH === WIDTH - 1) {
        output += '\n';
      }
    }
    this.screenRef.nativeElement.textContent = output;
  }
}
