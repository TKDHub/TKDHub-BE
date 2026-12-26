import { ChangeDetectionStrategy, Component } from '@angular/core';
import { IconComponent } from './icon';

/** The branded left half of the sign-in and sign-up screens. */
@Component({
  selector: 'app-auth-hero',
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="hero">
      <div class="ring"></div>
      <img src="brand/logo-light.png" alt="" class="mark" width="360" height="360">
      <div class="copy">
        <h1>Every belt,<br>every branch,<br><em>one place.</em></h1>
        <p>Manage who can do what across your dojos — users, roles, branches and access, all from a single console.</p>
        <ul>
          <li><ui-icon name="shield-check" [size]="16" />Role-based access for owners, managers, coaches and students</li>
          <li><ui-icon name="branch" [size]="16" />Assign people to the branches they run</li>
          <li><ui-icon name="activity" [size]="16" />Watch platform errors as they happen</li>
        </ul>
      </div>
    </section>`,
  styles: [`
    :host { display: contents; }
    .hero { position: relative; overflow: hidden; padding: 64px; display: flex; flex-direction: column; justify-content: flex-end; color: #f2f3f5; min-height: 100vh;
      background: radial-gradient(800px 600px at 20% 0%, #2a1015 0%, transparent 60%), radial-gradient(700px 500px at 100% 100%, #3a141a 0%, transparent 60%), #0a0b0d; }
    .hero::after { content: ''; position: absolute; inset: 0; background-image: linear-gradient(rgba(255,255,255,.035) 1px, transparent 1px), linear-gradient(90deg, rgba(255,255,255,.035) 1px, transparent 1px);
      background-size: 56px 56px; mask-image: radial-gradient(ellipse at 50% 40%, #000 0%, transparent 72%); -webkit-mask-image: radial-gradient(ellipse at 50% 40%, #000 0%, transparent 72%); pointer-events: none; }
    .ring { position: absolute; top: 8%; left: 50%; width: 560px; height: 560px; transform: translateX(-50%); border-radius: 50%; background: radial-gradient(circle, rgba(192,52,63,.35), transparent 65%); filter: blur(40px); }
    .mark { position: absolute; top: 9%; left: 0; right: 0; margin: 0 auto; width: min(430px, 60%); height: auto; animation: float 7s ease-in-out infinite; filter: drop-shadow(0 30px 50px rgba(192,52,63,.45)); z-index: 1; }
    .copy { position: relative; z-index: 2; max-width: 520px; }
    h1 { font-size: clamp(34px, 4.2vw, 56px); line-height: 1.02; letter-spacing: -.04em; }
    h1 em { font-style: normal; background: linear-gradient(90deg, #ff7782, var(--brand)); -webkit-background-clip: text; background-clip: text; color: transparent; }
    .copy p { margin: 18px 0 24px; color: #a8aeb6; font-size: 15.5px; line-height: 1.6; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 12px; color: #c9ced4; }
    li { display: flex; align-items: center; gap: 12px; } li ui-icon { color: var(--brand-400); }
    @media (max-width: 900px) { .hero { display: none; } }`],
})
export class AuthHeroComponent {}
