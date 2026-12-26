import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ConnectionService } from '../core/connection.service';
import { ThemeService } from '../core/theme.service';
import { ToastService } from '../core/toast.service';
import { errorMessage } from '../core/util';
import { AvatarComponent, RoleChipComponent } from '../ui/bits';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-settings',
  imports: [FormsModule, IconComponent, AvatarComponent, RoleChipComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="page-head"><div><h1>Settings</h1><p>Your account, appearance and the connection to the Identity API.</p></div></div>
      <div class="cols">
        <section class="card pad col">
          <div class="row" style="gap:16px">
            <ui-avatar [name]="auth.session()?.username ?? '?'" [size]="64" />
            <div><h3>{{ auth.session()?.username }}</h3><p class="muted">{{ auth.session()?.email }}</p>
              <div class="row wrap" style="gap:6px;margin-top:8px">@for (r of auth.session()?.roles ?? []; track r) { <ui-role-chip [role]="r" /> }</div></div>
          </div>
          <hr class="divider">
          <div class="kv"><span>Organization</span><b>{{ auth.session()?.tenant?.name }}</b><span>Subdomain</span><code>{{ auth.session()?.tenant?.subdomain }}</code>
            <span>Session expires</span><b>{{ expires() }}</b></div>
          <button class="btn danger" (click)="auth.logout()"><ui-icon name="logout" [size]="16" />Sign out</button>
        </section>

        <section class="card pad col">
          <h3>Change password</h3>
          <div class="field"><label>Current password</label><input class="input" type="password" [(ngModel)]="oldPw" autocomplete="current-password"></div>
          <div class="field"><label>New password</label><input class="input" type="password" [(ngModel)]="newPw" autocomplete="new-password"><span class="hint">8+ characters with upper &amp; lower case, a number and a symbol.</span></div>
          <div class="field"><label>Confirm new password</label><input class="input" type="password" [(ngModel)]="newPw2" autocomplete="new-password"></div>
          @if (pwErr()) { <p class="error-text">{{ pwErr() }}</p> }
          <button class="btn primary" (click)="changePw()" [disabled]="pwBusy()"><ui-icon name="key" [size]="16" />Update password</button>
        </section>

        <section class="card pad col">
          <h3>Appearance</h3>
          <div class="themes">
            <button [class.on]="theme.theme() === 'dark'" (click)="theme.set('dark')"><span class="sw dark"></span><ui-icon name="moon" [size]="16" />Dark</button>
            <button [class.on]="theme.theme() === 'light'" (click)="theme.set('light')"><span class="sw light"></span><ui-icon name="sun" [size]="16" />Light</button>
          </div>
        </section>

        <section class="card pad col">
          <h3>Connection</h3>
          <div class="field"><label>Identity API URL</label><input class="input" [(ngModel)]="url"></div>
          <div class="field"><label>REST key <span class="hint">X-Rest-Key</span></label><input class="input" type="password" [(ngModel)]="key" autocomplete="off"></div>
          <div class="row"><button class="btn" (click)="save()"><ui-icon name="check" [size]="16" />Save &amp; test</button>
            @if (state()) { <span class="hint" [style.color]="ok() ? 'var(--ok)' : '#ff6b75'">{{ state() }}</span> }</div>
          <p class="hint">Stored in this browser only. Anyone who can open this panel's developer tools can read it, so keep the panel on a trusted machine.</p>
        </section>
      </div>
    </div>`,
  styles: [`
    .cols { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; align-items: start; } .col { display: flex; flex-direction: column; gap: 16px; } h3 { font-size: 17px; }
    .kv { display: grid; grid-template-columns: 130px 1fr; gap: 10px; align-items: baseline; } .kv span { color: var(--muted); font-size: 12px; text-transform: uppercase; letter-spacing: .06em; font-weight: 600; }
    code { font-family: ui-monospace, Consolas, monospace; font-size: 13px; }
    .themes { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; } .themes button { display: flex; align-items: center; gap: 10px; padding: 12px; border-radius: 14px; background: var(--input-bg); border: 1px solid var(--border-strong); cursor: pointer; font-weight: 600; color: var(--text); transition: all .2s; }
    .themes button.on { border-color: var(--brand); box-shadow: 0 0 0 3px rgba(192,52,63,.16); } .sw { width: 34px; height: 34px; border-radius: 10px; border: 1px solid var(--border-strong); } .sw.dark { background: linear-gradient(135deg, #161a1d, #0c0e10); } .sw.light { background: linear-gradient(135deg, #fff, #ece9e5); }
    @media (max-width: 1000px) { .cols { grid-template-columns: 1fr; } }`],
})
export class SettingsComponent {
  readonly auth = inject(AuthService);
  readonly theme = inject(ThemeService);
  private readonly conn = inject(ConnectionService);
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);

  url = this.conn.url; key = this.conn.restKey;
  oldPw = ''; newPw = ''; newPw2 = '';
  readonly state = signal(''); readonly ok = signal(false);
  readonly pwErr = signal(''); readonly pwBusy = signal(false);

  expires() { const e = this.auth.session()?.expiresAt; return e ? new Date(e).toLocaleString() : '—'; }

  async save() {
    this.conn.save({ identityUrl: this.url, restKey: this.key });
    this.state.set('Checking…');
    try { await this.api.health(); this.ok.set(true); this.state.set('Connected.'); } catch { this.ok.set(false); this.state.set('Could not reach that URL.'); }
  }

  async changePw() {
    this.pwErr.set('');
    if (!this.oldPw || !this.newPw) return this.pwErr.set('Fill in both passwords.');
    if (this.newPw !== this.newPw2) return this.pwErr.set('The new passwords do not match.');
    this.pwBusy.set(true);
    try { await this.api.changePassword(this.oldPw, this.newPw); this.toast.ok('Password updated'); this.oldPw = this.newPw = this.newPw2 = ''; }
    catch (e) { this.pwErr.set(errorMessage(e)); }
    finally { this.pwBusy.set(false); }
  }
}
