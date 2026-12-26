import { TranslatePipe } from '../core/i18n';
import { ChangeDetectionStrategy, Component, ElementRef, HostListener, inject } from '@angular/core';
import { IconComponent } from './icon';

/** The branded, animated left half of the sign-in and sign-up screens. */
@Component({
  selector: 'app-auth-hero',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="hero" #hero>
      <div class="blob b1"></div><div class="blob b2"></div><div class="blob b3"></div>
      <div class="grid-bg"></div>
      @for (e of embers; track $index) {
        <i class="ember" [style.left.%]="e.x" [style.width.px]="e.s" [style.height.px]="e.s"
           [style.animation-delay.s]="e.d" [style.animation-duration.s]="e.t" [style.--dx.px]="e.dx"></i>
      }

      <div class="stage">
        <div class="parallax">
          <div class="halo"></div>
          <div class="halo h2"></div>
          <img src="brand/logo-light.png" alt="" class="mark" width="360" height="360">
        </div>
      </div>

      <div class="copy">
        <h1>
          <span class="ln" style="--d:.15s">{{ 'Every belt,' | t }}</span>
          <span class="ln" style="--d:.3s">{{ 'every branch,' | t }}</span>
          <span class="ln" style="--d:.45s"><em>{{ 'one place.' | t }}</em></span>
        </h1>
        <p class="fade" style="--d:.7s">{{ 'Manage who can do what across your dojos — users, roles, branches and access, all from a single console.' | t }}</p>
        <ul>
          <li class="slide" style="--d:.9s"><ui-icon name="shield-check" [size]="16" />{{ 'Role-based access for owners, managers, coaches and students' | t }}</li>
          <li class="slide" style="--d:1.05s"><ui-icon name="branch" [size]="16" />{{ 'Assign people to the branches they run' | t }}</li>
          <li class="slide" style="--d:1.2s"><ui-icon name="activity" [size]="16" />{{ 'Watch platform errors as they happen' | t }}</li>
        </ul>
      </div>
    </section>`,
  styles: [`
    :host { display: contents; }
    .hero { position: relative; overflow: hidden; padding: 64px; display: flex; flex-direction: column; justify-content: flex-end; color: #f2f3f5; min-height: 100vh; background: #0a0b0d; isolation: isolate; }

    /* drifting colour fields */
    .blob { position: absolute; border-radius: 50%; filter: blur(70px); opacity: .55; z-index: -2; will-change: transform; }
    .b1 { width: 560px; height: 560px; left: -140px; top: -120px; background: #7a1d27; animation: drift 16s ease-in-out infinite; }
    .b2 { width: 520px; height: 520px; right: -160px; bottom: -140px; background: #b4303b; opacity: .38; animation: drift 20s ease-in-out -6s infinite reverse; }
    .b3 { width: 360px; height: 360px; left: 35%; top: 30%; background: #3a141a; animation: drift 24s ease-in-out -12s infinite; }
    .grid-bg { position: absolute; inset: 0; z-index: -1; background-image: linear-gradient(rgba(255,255,255,.04) 1px, transparent 1px), linear-gradient(90deg, rgba(255,255,255,.04) 1px, transparent 1px);
      background-size: 56px 56px; mask-image: radial-gradient(ellipse at 50% 38%, #000 0%, transparent 70%); -webkit-mask-image: radial-gradient(ellipse at 50% 38%, #000 0%, transparent 70%); animation: grid-pan 30s linear infinite; }

    /* rising embers */
    .ember { position: absolute; bottom: -20px; border-radius: 50%; z-index: -1; background: radial-gradient(circle, #ff8a93, rgba(192,52,63,0) 70%); opacity: 0; animation: ember linear infinite; }

    /* logo stage */
    .stage { position: absolute; top: 7%; left: 0; right: 0; display: grid; place-items: center; z-index: 1; pointer-events: none; }
    .parallax { position: relative; width: min(430px, 62%, 44vh); aspect-ratio: 1; transform: translate3d(calc(var(--mx, 0) * 22px), calc(var(--my, 0) * 16px), 0); transition: transform .5s var(--ease); }
    .halo { position: absolute; inset: -12%; border-radius: 50%; filter: blur(34px); opacity: .85;
      background: conic-gradient(from 0deg, transparent 0 8%, rgba(192,52,63,.75) 20%, transparent 38%, rgba(255,120,130,.5) 60%, transparent 78%);
      animation: spin 14s linear infinite; }
    .halo.h2 { inset: 4%; opacity: .5; animation-duration: 22s; animation-direction: reverse; }
    .mark { position: relative; width: 100%; height: 100%; animation: logo-in 1.1s var(--ease) both, float 7s ease-in-out 1.1s infinite;
      filter: drop-shadow(0 30px 50px rgba(192,52,63,.5)); }

    /* copy */
    .copy { position: relative; z-index: 2; max-width: 520px; }
    h1 { font-size: clamp(34px, 4.2vw, 56px); line-height: 1.04; letter-spacing: -.04em; }
    .ln { display: block; overflow: hidden; padding-bottom: .06em; animation: line-in .9s var(--ease) both; animation-delay: var(--d); }
    h1 em { font-style: normal; background: linear-gradient(100deg, #ff7782 0%, #b4303b 40%, #ffb3b9 55%, #b4303b 70%, #ff7782 100%); background-size: 250% 100%;
      -webkit-background-clip: text; background-clip: text; color: transparent; animation: sheen 5s linear 1.4s infinite; }
    .copy p { margin: 18px 0 24px; color: #a8aeb6; font-size: 15.5px; line-height: 1.6; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 12px; color: #c9ced4; }
    li { display: flex; align-items: center; gap: 12px; } li ui-icon { color: var(--brand-400); transition: transform .3s var(--ease); } li:hover ui-icon { transform: scale(1.25) rotate(-8deg); }
    .fade { animation: fade .9s ease both; animation-delay: var(--d); }
    .slide { animation: slide-in .7s var(--ease) both; animation-delay: var(--d); }

    @keyframes drift { 0%, 100% { transform: translate3d(0, 0, 0) scale(1); } 33% { transform: translate3d(60px, 40px, 0) scale(1.12); } 66% { transform: translate3d(-30px, 70px, 0) scale(.94); } }
    @keyframes grid-pan { to { background-position: 56px 56px; } }
    @keyframes ember { 0% { transform: translate3d(0, 0, 0) scale(.5); opacity: 0; } 12% { opacity: .9; } 100% { transform: translate3d(var(--dx), -105vh, 0) scale(1.2); opacity: 0; } }
    @keyframes logo-in { from { opacity: 0; transform: scale(.82) rotate(-8deg); filter: blur(12px) drop-shadow(0 30px 50px rgba(192,52,63,.5)); } to { opacity: 1; transform: none; } }
    @keyframes line-in { from { opacity: 0; transform: translateY(70%) skewY(4deg); } to { opacity: 1; transform: none; } }
    @keyframes slide-in { from { opacity: 0; transform: translateX(calc(-24px * var(--dx))); } to { opacity: 1; transform: none; } }
    @keyframes sheen { to { background-position: -250% 0; } }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 900px) { .hero { display: none; } }
    @media (prefers-reduced-motion: reduce) { .blob, .grid-bg, .ember, .halo, .mark, h1 em { animation: none !important; } }`],
})
export class AuthHeroComponent {
  private readonly el = inject<ElementRef<HTMLElement>>(ElementRef);

  /** A fixed scatter of embers: position, size, delay, duration and sideways drift. */
  readonly embers = Array.from({ length: 18 }, (_, i) => {
    const r = (n: number) => { const x = Math.sin((i + 1) * 12.9898 + n * 78.233) * 43758.5453; return x - Math.floor(x); };
    return { x: Math.round(r(1) * 100), s: 3 + Math.round(r(2) * 6), d: -r(3) * 14, t: 9 + r(4) * 9, dx: Math.round((r(5) - 0.5) * 120) };
  });

  @HostListener('window:mousemove', ['$event'])
  onMove(e: MouseEvent): void {
    const hero = this.el.nativeElement.querySelector<HTMLElement>('.hero');
    if (!hero) return;
    hero.style.setProperty('--mx', String((e.clientX / window.innerWidth - 0.5) * 2));
    hero.style.setProperty('--my', String((e.clientY / window.innerHeight - 0.5) * 2));
  }
}
