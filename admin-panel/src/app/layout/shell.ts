import { TranslatePipe } from '../core/i18n';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { ThemeService } from '../core/theme.service';
import { AvatarComponent } from '../ui/bits';
import { LangToggleComponent } from '../ui/lang-toggle';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent, AvatarComponent, LangToggleComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="shell">
      <button class="burger btn icon" (click)="open.set(true)" [attr.aria-label]="'Menu' | t"><ui-icon name="menu" /></button>
      @if (open()) { <div class="veil" (click)="open.set(false)"></div> }

      <aside class="side" [class.open]="open()">
        <a class="brand" routerLink="/" (click)="open.set(false)">
          <img [src]="theme.theme() === 'dark' ? 'brand/logo-light.png' : 'brand/logo-dark.png'" alt="TKDHub" width="46" height="46">
          <span><b>TKD<i>Hub</i></b><small>{{ auth.isRoot() ? ('Platform Root' | t) : ('Identity Admin' | t) }}</small></span>
        </a>

        <nav>
          <span class="group">{{ 'Overview' | t }}</span>
          <a routerLink="/dashboard" routerLinkActive="on" (click)="open.set(false)"><ui-icon name="dashboard" />{{ 'Dashboard' | t }}</a>
          <span class="group">{{ 'Access' | t }}</span>
          <a routerLink="/users" routerLinkActive="on" (click)="open.set(false)"><ui-icon name="users" />{{ 'Users' | t }}</a>
          <a routerLink="/roles" routerLinkActive="on" (click)="open.set(false)"><ui-icon name="shield-check" />{{ 'Roles & permissions' | t }}</a>
          <a routerLink="/branches" routerLinkActive="on" (click)="open.set(false)"><ui-icon name="branch" />{{ 'Branches' | t }}</a>
          <span class="group">{{ 'Platform' | t }}</span>
          <a routerLink="/tenants" routerLinkActive="on" (click)="open.set(false)"><ui-icon name="building" />{{ auth.isRoot() ? ('Tenants' | t) : ('Organization' | t) }}</a>
          @if (auth.isRoot()) { <a routerLink="/logs" routerLinkActive="on" (click)="open.set(false)"><ui-icon name="bug" />{{ 'Error logs' | t }}</a> }
          <a routerLink="/settings" routerLinkActive="on" (click)="open.set(false)"><ui-icon name="settings" />{{ 'Settings' | t }}</a>
        </nav>

        <div class="foot">
          <ui-lang-toggle />
          <button class="btn sm ghost theme" (click)="theme.toggle()">
            <ui-icon [name]="theme.theme() === 'dark' ? 'sun' : 'moon'" [size]="16" />{{ theme.theme() === 'dark' ? ('Light mode' | t) : ('Dark mode' | t) }}
          </button>
          @if (auth.session(); as s) {
            <div class="me card">
              <ui-avatar [name]="s.username" [size]="38" />
              <div class="grow"><b class="truncate">{{ s.username }}</b><small class="truncate">{{ auth.isRoot() ? ('Root · all centers' | t) : s.tenant.name }}</small></div>
              <button class="btn icon sm ghost" (click)="auth.logout()" [attr.aria-label]="'Sign out' | t" [title]="'Sign out' | t"><ui-icon name="logout" [size]="16" /></button>
            </div>
          }
        </div>
      </aside>

      <main><router-outlet /></main>
    </div>`,
  styles: [`
    .shell { min-height: 100vh; display: grid; grid-template-columns: var(--sidebar-w) minmax(0, 1fr); position: relative; }
    .shell::before { content: ''; animation: breathe 9s ease-in-out infinite; position: fixed; inset: 0; pointer-events: none; z-index: 0;
      background: radial-gradient(900px 500px at 85% -10%, rgba(192,52,63,.13), transparent 60%), radial-gradient(700px 500px at 0% 110%, rgba(192,52,63,.07), transparent 60%); }
    main { position: relative; z-index: 1; min-width: 0; }
    .side { position: sticky; top: 0; height: 100vh; display: flex; flex-direction: column; padding: 22px 16px 16px; z-index: 2;
      background: linear-gradient(180deg, var(--surface), var(--bg-2)); border-inline-end: 1px solid var(--border); }
    .brand { display: flex; align-items: center; gap: 12px; padding: 4px 8px 22px; }
    .brand img { filter: drop-shadow(0 6px 14px var(--brand-glow)); transition: transform .6s var(--ease); } .brand:hover img { transform: rotate(360deg) scale(1.08); }
    .brand b { font-family: var(--font-display); font-size: 21px; letter-spacing: -.03em; display: block; line-height: 1.05; }
    .brand i { font-style: normal; color: var(--brand); }
    .brand small { color: var(--muted); font-size: 10.5px; text-transform: uppercase; letter-spacing: .18em; font-weight: 600; }
    nav { display: flex; flex-direction: column; gap: 3px; overflow: auto; flex: 1; padding-inline-end: 2px; }
    .group { font-size: 10.5px; text-transform: uppercase; letter-spacing: .14em; color: var(--muted); font-weight: 700; padding: 18px 12px 8px; }
    nav a { display: flex; align-items: center; gap: 12px; height: 42px; padding: 0 12px; border-radius: 12px; color: var(--text-2); font-weight: 550;
      position: relative; transition: background .2s, color .2s; }
    nav a { animation: nav-in .5s var(--ease) both; } nav a:nth-of-type(1) { animation-delay: .05s; } nav a:nth-of-type(2) { animation-delay: .1s; } nav a:nth-of-type(3) { animation-delay: .15s; } nav a:nth-of-type(4) { animation-delay: .2s; } nav a:nth-of-type(5) { animation-delay: .25s; } nav a:nth-of-type(6) { animation-delay: .3s; } nav a:nth-of-type(7) { animation-delay: .35s; }
    nav a ui-icon { transition: transform .25s var(--ease); } nav a:hover ui-icon { transform: translateX(calc(3px * var(--dx))) scale(1.12); }
    nav a:hover { background: var(--row-hover); color: var(--text); }
    @keyframes nav-in { from { opacity: 0; transform: translateX(calc(-16px * var(--dx))); } to { opacity: 1; transform: none; } }
    nav a.on { color: var(--text); background: linear-gradient(90deg, rgba(192,52,63,.2), rgba(192,52,63,.04)); box-shadow: 0 0 0 1px rgba(192,52,63,.22) inset; }
    nav a.on::before { animation: grow-y .45s var(--ease) both; transform-origin: center; content: ''; position: absolute; inset-inline-start: -16px; top: 10px; bottom: 10px; width: 4px; border-radius: 0; border-start-end-radius: 4px; border-end-end-radius: 4px; background: var(--brand); box-shadow: 0 0 14px var(--brand-glow); }
    nav a.on ui-icon { color: var(--brand-400); }
    @keyframes grow-y { from { transform: scaleY(0); } to { transform: scaleY(1); } }
    .foot { display: flex; flex-direction: column; gap: 10px; padding-top: 12px; }
    .theme { justify-content: flex-start; color: var(--text-2); }
    .me { display: flex; align-items: center; gap: 10px; padding: 10px; border-radius: 14px; background: var(--surface-2); }
    .me .grow { display: flex; flex-direction: column; line-height: 1.25; } .me b { font-size: 13px; } .me small { color: var(--muted); font-size: 11.5px; }
    .burger { display: none; position: fixed; top: 14px; inset-inline-start: 14px; z-index: 30; }
    .veil { position: fixed; inset: 0; background: rgba(0,0,0,.55); z-index: 40; backdrop-filter: blur(3px); }
    @media (max-width: 960px) {
      .shell { grid-template-columns: 1fr; }
      .burger { display: inline-flex; }
      .side { position: fixed; inset-inline-start: 0; top: 0; bottom: 0; width: 280px; transform: translateX(calc(-102% * var(--dx))); transition: transform .3s var(--ease); z-index: 50; }
      .side.open { transform: none; box-shadow: var(--shadow-pop); }
      main { padding-top: 56px; }
    }`],
})
export class ShellComponent {
  readonly auth = inject(AuthService);
  readonly theme = inject(ThemeService);
  readonly open = signal(false);
}
