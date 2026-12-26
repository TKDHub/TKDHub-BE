import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { ThemeService } from '../core/theme.service';
import { ToastService } from '../core/toast.service';
import { errorMessage } from '../core/util';
import { AuthHeroComponent } from '../ui/auth-hero';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-signup',
  imports: [FormsModule, RouterLink, IconComponent, AuthHeroComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="wrap">
      <app-auth-hero />
      <section class="form-side">
        <button class="btn icon ghost tgl" (click)="theme.toggle()" aria-label="Toggle theme"><ui-icon [name]="theme.theme() === 'dark' ? 'sun' : 'moon'" /></button>
        <form class="card pad box stagger" (ngSubmit)="submit()">
          <img [src]="theme.theme() === 'dark' ? 'brand/logo-light.png' : 'brand/logo-dark.png'" alt="TKDHub" width="64" height="64" class="small-mark">
          <h2>Create your center</h2>
          <p class="muted sub">Set up your dojo and its owner account in one step.</p>

          <div class="field"><label for="c">Center name</label>
            <div class="input-wrap"><span class="lead"><ui-icon name="building" [size]="17" /></span>
              <input id="c" class="input" name="center" [(ngModel)]="centerName" autocomplete="organization" placeholder="Dragon Taekwondo Academy"></div></div>

          <div class="grid-2">
            <div class="field"><label for="n">Username</label>
              <div class="input-wrap"><span class="lead"><ui-icon name="user" [size]="17" /></span>
                <input id="n" class="input" name="username" [(ngModel)]="username" autocomplete="username" placeholder="jane.doe"></div></div>
            <div class="field"><label for="ph">Phone <span class="hint">optional</span></label>
              <div class="input-wrap"><span class="lead"><ui-icon name="phone" [size]="17" /></span>
                <input id="ph" class="input" name="phone" [(ngModel)]="phone" autocomplete="tel" placeholder="+1 555 0100"></div></div>
          </div>

          <div class="field"><label for="e">Email</label>
            <div class="input-wrap"><span class="lead"><ui-icon name="mail" [size]="17" /></span>
              <input id="e" class="input" type="email" name="email" [(ngModel)]="email" autocomplete="email" placeholder="you@yourdojo.com"></div></div>

          <div class="grid-2">
            <div class="field"><label for="p">Password</label>
              <div class="input-wrap"><span class="lead"><ui-icon name="lock" [size]="17" /></span>
                <input id="p" class="input" [type]="show() ? 'text' : 'password'" name="password" [(ngModel)]="password" (ngModelChange)="pw.set($event)" autocomplete="new-password" placeholder="••••••••"></div></div>
            <div class="field"><label for="p2">Confirm</label>
              <div class="input-wrap"><span class="lead"><ui-icon name="lock" [size]="17" /></span>
                <input id="p2" class="input" [type]="show() ? 'text' : 'password'" name="confirm" [(ngModel)]="confirm" autocomplete="new-password" placeholder="••••••••">
                <button type="button" class="btn icon sm ghost trail" (click)="show.set(!show())" aria-label="Show or hide passwords"><ui-icon [name]="show() ? 'eye-off' : 'eye'" [size]="16" /></button></div></div>
          </div>

          <ul class="rules">
            @for (r of rules(); track r.label) { <li [class.ok]="r.ok"><ui-icon [name]="r.ok ? 'check' : 'x'" [size]="12" [stroke]="3" />{{ r.label }}</li> }
          </ul>

          <div class="field"><label for="b">First branch <span class="hint">optional — you can add more later</span></label>
            <div class="input-wrap"><span class="lead"><ui-icon name="pin" [size]="17" /></span>
              <input id="b" class="input" name="branch" [(ngModel)]="firstBranch" placeholder="Main branch"></div></div>

          @if (error()) { <div class="err"><ui-icon name="alert" [size]="16" />{{ error() }}</div> }

          <button class="btn primary pulse block lg" type="submit" [disabled]="busy()">
            @if (busy()) { <span class="spinner"></span> Creating your center… } @else { Create center }
          </button>
          <p class="switch-line">Already have an account? <a routerLink="/login">Sign in</a></p>
        </form>
      </section>
    </div>`,
  styles: [`
    .wrap { min-height: 100vh; display: grid; grid-template-columns: 1.1fr 1fr; background: var(--bg); }
    .form-side { position: relative; display: flex; flex-direction: column; align-items: center; justify-content: center; padding: 32px 24px; }
    .tgl { position: absolute; top: 20px; right: 20px; }
    .box { width: min(520px, 100%); display: flex; flex-direction: column; gap: 16px; padding: 32px; box-shadow: var(--shadow-pop); animation: rise .6s var(--ease) both; }
    .small-mark { display: none; } h2 { font-size: 27px; } .sub { margin-top: -8px; }
    .lg { height: 46px; font-size: 14.5px; }
    .rules { list-style: none; margin: -4px 0 0; padding: 0; display: flex; flex-wrap: wrap; gap: 6px 14px; }
    .rules li { display: flex; align-items: center; gap: 6px; font-size: 12px; color: var(--muted); } .rules li.ok { color: var(--ok); }
    .err { display: flex; gap: 10px; align-items: center; padding: 11px 14px; border-radius: 12px; background: rgba(229,72,77,.1); color: #ff7b83; border: 1px solid rgba(229,72,77,.3); font-size: 13px; }
    .switch-line { text-align: center; color: var(--muted); padding-top: 14px; border-top: 1px solid var(--border); }
    .switch-line a { color: var(--brand-400); font-weight: 600; } .switch-line a:hover { text-decoration: underline; }
    @media (max-width: 900px) { .wrap { grid-template-columns: 1fr; } .small-mark { display: block; } }`],
})
export class SignupComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  readonly theme = inject(ThemeService);

  centerName = ''; username = ''; email = ''; phone = ''; password = ''; confirm = ''; firstBranch = '';
  readonly pw = signal('');
  readonly show = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');

  readonly rules = computed(() => {
    const p = this.pw();
    return [
      { label: '8+ characters', ok: p.length >= 8 }, { label: 'Uppercase', ok: /[A-Z]/.test(p) }, { label: 'Lowercase', ok: /[a-z]/.test(p) },
      { label: 'Number', ok: /[0-9]/.test(p) }, { label: 'Symbol', ok: /[^a-zA-Z0-9]/.test(p) },
    ];
  });

  async submit(): Promise<void> {
    if (this.busy()) return;
    this.error.set('');
    const centerName = this.centerName.trim(), username = this.username.trim(), email = this.email.trim();
    if (centerName.length < 2) return this.error.set('Give your center a name.');
    if (username.length < 3) return this.error.set('Username must be at least 3 characters.');
    if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email)) return this.error.set('Enter a valid email address.');
    if (this.rules().some(r => !r.ok)) return this.error.set('Choose a stronger password — see the checklist.');
    if (this.password !== this.confirm) return this.error.set('The passwords do not match.');
    this.busy.set(true);
    try {
      await this.auth.signUp({ centerName, username, email, phone: this.phone.trim(), password: this.password, firstBranch: this.firstBranch });
      this.toast.ok('Welcome to TKDHub', `${centerName} is ready.`);
      await this.router.navigate(['/dashboard']);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally { this.busy.set(false); }
  }
}
