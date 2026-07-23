import { AfterViewInit, Component, ElementRef, OnDestroy, PLATFORM_ID, ViewChild, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

const WIDTH = 60;
const HEIGHT = 30;
const CHARS = '.,-~:;=!*#$@';

/**
 * Classic rotating-torus ASCII-art renderer (the "donut.c" algorithm),
 * matching the site's default hero visual. Runs client-side only.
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

  ngAfterViewInit(): void {
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }
    this.loop();
  }

  ngOnDestroy(): void {
    if (this.frameId !== null) {
      cancelAnimationFrame(this.frameId);
    }
  }

  private loop = (): void => {
    this.render();
    this.angleA += 0.025;
    this.angleB += 0.012;
    this.frameId = requestAnimationFrame(this.loop);
  };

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
