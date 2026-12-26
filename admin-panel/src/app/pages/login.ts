import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ConnectionService } from '../core/connection.service';
import { ThemeService } from '../core/theme.service';
import { errorMessage } from '../core/util';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-login',
  imports: [FormsModule, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="wrap">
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
      </section>

      <section class="form-side">
        <button class="btn icon ghost tgl" (click)="theme.toggle()" aria-label="Toggle theme"><ui-icon [name]="theme.theme() === 'dark' ? 'sun' : 'moon'" /></button>
        <form class="card pad box" (ngSubmit)="submit()" #f="ngForm">
          <img [src]="theme.theme() === 'dark' ? 'brand/logo-light.png' : 'brand/logo-dark.png'" alt="TKDHub" width="64" height="64" class="small-mark">
          <h2>Welcome back</h2>
          <p class="muted sub">Sign in with your owner account to open the console.</p>

          <div class="field">
            <label for="u">Username or email</label>
            <div class="input-wrap"><span class="lead"><ui-icon name="user" [size]="17" /></span>
              <input id="u" class="input" name="username" [(ngModel)]="username" required autocomplete="username" autofocus placeholder="owner@yourdojo.com"></div>
          </div>
          <div class="field">
            <label for="p">Password</label>
            <div class="input-wrap"><span class="lead"><ui-icon name="lock" [size]="17" /></span>
              <input id="p" class="input" name="password" [type]="show() ? 'text' : 'password'" [(ngModel)]="password" required autocomplete="current-password" placeholder="••••••••">
              <button type="button" class="btn icon sm ghost trail" (click)="show.set(!show())" [attr.aria-label]="show() ? 'Hide password' : 'Show password'"><ui-icon [name]="show() ? 'eye-off' : 'eye'" [size]="16" /></button></div>
          </div>

          @if (error()) { <div class="err"><ui-icon name="alert" [size]="16" />{{ error() }}</div> }

          <button class="btn primary block lg" type="submit" [disabled]="busy() || !f.valid">
            @if (busy()) { <span class="spinner"></span> Signing in… } @else { Sign in }
          </button>

          <button type="button" class="conn-toggle" (click)="adv.set(!adv())">
            <ui-icon name="server" [size]="15" />Connection<span class="grow"></span>
            <span class="muted mono">{{ conn.url }}</span><ui-icon [name]="adv() ? 'chevron' : 'chevron-right'" [size]="15" />
          </button>
          @if (adv() || !conn.restKey) {
            <div class="adv">
              <div class="field"><label for="url">Identity API URL</label><input id="url" class="input" name="url" [(ngModel)]="url" placeholder="http://localhost:5106"></div>
              <div class="field"><label for="key">REST key <span class="hint">sent as X-Rest-Key</span></label>
                <input id="key" class="input" name="key" type="password" [(ngModel)]="key" placeholder="the service's shared key" autocomplete="off"></div>
              <button type="button" class="btn sm" (click)="saveConn()"><ui-icon name="check" [size]="15" />Save &amp; test</button>
              @if (connState()) { <span class="hint" [style.color]="connOk() ? 'var(--ok)' : '#ff6b75'">{{ connState() }}</span> }
            </div>
          }
        </form>
        <p class="legal muted">© TKDHub · Only center owners can sign in here.</p>
      </section>
    </div>`,
  styles: [`
    .wrap { min-height: 100vh; display: grid; grid-template-columns: 1.1fr 1fr; background: var(--bg); }
    .hero { position: relative; overflow: hidden; padding: 64px; display: flex; flex-direction: column; justify-content: flex-end; color: #f2f3f5;
      background: radial-gradient(800px 600px at 20% 0%, #2a1015 0%, transparent 60%), radial-gradient(700px 500px at 100% 100%, #3a141a 0%, transparent 60%), #0a0b0d; }
    .hero::after { content: ''; position: absolute; inset: 0; background-image: linear-gradient(var(--grid-line) 1px, transparent 1px), linear-gradient(90deg, var(--grid-line) 1px, transparent 1px);
      background-size: 56px 56px; mask-image: radial-gradient(ellipse at 50% 40%, #000 0%, transparent 72%); -webkit-mask-image: radial-gradient(ellipse at 50% 40%, #000 0%, transparent 72%); pointer-events: none; }
    .ring { position: absolute; top: 8%; left: 50%; width: 560px; height: 560px; transform: translateX(-50%); border-radius: 50%; background: radial-gradient(circle, rgba(192,52,63,.35), transparent 65%); filter: blur(40px); }
    .mark { position: absolute; top: 9%; left: 0; right: 0; margin: 0 auto; width: min(430px, 60%); height: auto; animation: float 7s ease-in-out infinite; filter: drop-shadow(0 30px 50px rgba(192,52,63,.45)); z-index: 1; }
    .copy { position: relative; z-index: 2; max-width: 520px; }
    h1 { font-size: clamp(34px, 4.2vw, 56px); line-height: 1.02; letter-spacing: -.04em; }
    h1 em { font-style: normal; background: linear-gradient(90deg, #ff7782, var(--brand)); -webkit-background-clip: text; background-clip: text; color: transparent; }
    .copy p { margin: 18px 0 24px; color: #a8aeb6; font-size: 15.5px; line-height: 1.6; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: 12px; color: #c9ced4; }
    li { display: flex; align-items: center; gap: 12px; } li ui-icon { color: var(--brand-400); }
    .form-side { position: relative; display: flex; flex-direction: column; align-items: center; justify-content: center; padding: 40px 24px; gap: 22px; }
    .tgl { position: absolute; top: 20px; right: 20px; }
    .box { width: min(440px, 100%); display: flex; flex-direction: column; gap: 18px; padding: 34px; box-shadow: var(--shadow-pop); animation: rise .6s var(--ease) both; }
    .small-mark { display: none; margin: -6px 0 -6px; }
    h2 { font-size: 27px; } .sub { margin-top: -10px; }
    .lg { height: 46px; font-size: 14.5px; }
    .err { display: flex; gap: 10px; align-items: center; padding: 11px 14px; border-radius: 12px; background: rgba(229,72,77,.1); color: #ff7b83; border: 1px solid rgba(229,72,77,.3); font-size: 13px; }
    .conn-toggle { display: flex; align-items: center; gap: 8px; border: 0; background: transparent; color: var(--text-2); cursor: pointer; font-size: 12.5px; font-weight: 600; padding: 6px 2px; border-top: 1px solid var(--border); padding-top: 16px; }
    .conn-toggle .mono { font-weight: 400; font-size: 11.5px; max-width: 160px; overflow: hidden; text-overflow: ellipsis; }
    .adv { display: flex; flex-direction: column; gap: 14px; animation: rise .35s var(--ease) both; }
    .legal { font-size: 12px; }
    @media (max-width: 900px) { .wrap { grid-template-columns: 1fr; } .hero { display: none; } .small-mark { display: block; } }`],
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  readonly conn = inject(ConnectionService);
  readonly theme = inject(ThemeService);

  username = '';
  password = '';
  url = this.conn.url;
  key = this.conn.restKey;

  readonly busy = signal(false);
  readonly show = signal(false);
  readonly adv = signal(false);
  readonly error = signal('');
  readonly connState = signal('');
  readonly connOk = signal(false);

  async saveConn(): Promise<void> {
    this.conn.save({ identityUrl: this.url, restKey: this.key });
    this.connState.set('Checking…');
    try { await this.api.health(); this.connOk.set(true); this.connState.set('Connected to the Identity API.'); }
    catch { this.connOk.set(false); this.connState.set('Could not reach that URL.'); }
  }

  async submit(): Promise<void> {
    if (this.busy()) return;
    this.error.set('');
    if (!this.conn.restKey) { this.adv.set(true); this.error.set('Add the REST key under Connection first.'); return; }
    this.busy.set(true);
    try {
      await this.auth.login(this.username.trim(), this.password);
      await this.router.navigate(['/dashboard']);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally { this.busy.set(false); }
  }
}
