import { TranslatePipe } from '../core/i18n';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { ThemeService } from '../core/theme.service';
import { errorMessage } from '../core/util';
import { IconComponent } from '../ui/icon';
import { LangToggleComponent } from '../ui/lang-toggle';
import { AuthHeroComponent } from '../ui/auth-hero';

@Component({
  selector: 'app-login',
  imports: [FormsModule, IconComponent, LangToggleComponent, AuthHeroComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="wrap">
      <app-auth-hero />
      <section class="form-side">
        <div class="tgl"><ui-lang-toggle /><button class="btn icon ghost" (click)="theme.toggle()" [attr.aria-label]="'Toggle theme' | t"><ui-icon [name]="theme.theme() === 'dark' ? 'sun' : 'moon'" /></button></div>
        <form class="card pad box stagger" (ngSubmit)="submit()" #f="ngForm">
          <img [src]="theme.theme() === 'dark' ? 'brand/logo-light.png' : 'brand/logo-dark.png'" alt="TKDHub" width="64" height="64" class="small-mark">
          <h2>{{ 'Welcome back' | t }}</h2>
          <p class="muted sub">{{ 'Sign in with your owner account to open the console.' | t }}</p>

          <div class="field">
            <label for="u">{{ 'Username or email' | t }}</label>
            <div class="input-wrap"><span class="lead"><ui-icon name="user" [size]="17" /></span>
              <input id="u" class="input" name="username" [(ngModel)]="username" required autocomplete="username" autofocus placeholder="owner@yourdojo.com"></div>
          </div>
          <div class="field">
            <label for="p">{{ 'Password' | t }}</label>
            <div class="input-wrap"><span class="lead"><ui-icon name="lock" [size]="17" /></span>
              <input id="p" class="input" name="password" [type]="show() ? 'text' : 'password'" [(ngModel)]="password" required autocomplete="current-password" placeholder="••••••••">
              <button type="button" class="btn icon sm ghost trail" (click)="show.set(!show())" [attr.aria-label]="show() ? 'Hide password' : 'Show password'"><ui-icon [name]="show() ? 'eye-off' : 'eye'" [size]="16" /></button></div>
          </div>

          @if (error()) { <div class="err"><ui-icon name="alert" [size]="16" />{{ error() }}</div> }

          <button class="btn primary pulse block lg" type="submit" [disabled]="busy() || !f.valid">
            @if (busy()) { <span class="spinner"></span> {{ 'Signing in…' | t }} } @else { {{ 'Sign in' | t }} }
          </button>

        </form>
        <p class="legal muted">© TKDHub</p>
      </section>
    </div>`,
  styles: [`
    .wrap { min-height: 100vh; display: grid; grid-template-columns: 1.1fr 1fr; background: var(--bg); }
    .form-side { position: relative; display: flex; flex-direction: column; align-items: center; justify-content: center; padding: 40px 24px; gap: 22px; }
    .tgl { position: absolute; top: 20px; inset-inline-end: 20px; display: flex; gap: 8px; align-items: center; }
    .box { width: min(440px, 100%); display: flex; flex-direction: column; gap: 18px; padding: 34px; box-shadow: var(--shadow-pop); animation: rise .6s var(--ease) both; }
    .small-mark { display: none; margin: -6px 0 -6px; }
    h2 { font-size: 27px; } .sub { margin-top: -10px; }
    .lg { height: 46px; font-size: 14.5px; }
    .err { display: flex; gap: 10px; align-items: center; padding: 11px 14px; border-radius: 12px; background: rgba(229,72,77,.1); color: #ff7b83; border: 1px solid rgba(229,72,77,.3); font-size: 13px; }
    .switch-line { text-align: center; color: var(--muted); padding-top: 6px; border-top: 1px solid var(--border); padding-top: 16px; }
    .switch-line a { color: var(--brand-400); font-weight: 600; } .switch-line a:hover { text-decoration: underline; }
    .legal { font-size: 12px; }
    @media (max-width: 900px) { .wrap { grid-template-columns: 1fr; } .small-mark { display: block; } }`],
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly theme = inject(ThemeService);

  username = '';
  password = '';
  readonly busy = signal(false);
  readonly show = signal(false);
  readonly error = signal('');

  async submit(): Promise<void> {
    if (this.busy()) return;
    this.error.set('');
    this.busy.set(true);
    try {
      await this.auth.login(this.username.trim(), this.password);
      await this.router.navigate(['/dashboard']);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally { this.busy.set(false); }
  }
}
