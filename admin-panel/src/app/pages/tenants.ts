import { TranslatePipe, tr } from '../core/i18n';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Tenant } from '../core/models';
import { StoreService } from '../core/store.service';
import { ToastService } from '../core/toast.service';
import { errorMessage } from '../core/util';
import { EmptyComponent, PagerComponent } from '../ui/bits';
import { IconComponent } from '../ui/icon';
import { DrawerComponent } from '../ui/overlays';
import { PhoneInputComponent } from '../ui/phone-input';

@Component({
  selector: 'app-tenants',
  imports: [FormsModule, IconComponent, EmptyComponent, DrawerComponent, PhoneInputComponent, PagerComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="page-head">
        <div>
          <h1>{{ auth.isRoot() ? ('Tenants' | t) : ('Organization' | t) }}</h1>
          <p>{{ auth.isRoot() ? ('Every center on the platform. Create new ones and manage their details.' | t) : ('Your organization on the Identity service, with its seats and contact details.' | t) }}</p>
        </div>
        <div class="row">
          <button class="btn" (click)="load()"><ui-icon name="refresh" [size]="16" />{{ 'Refresh' | t }}</button>
          @if (auth.isRoot()) { <button class="btn primary" (click)="openNew()"><ui-icon name="plus" [size]="16" />{{ 'New center' | t }}</button> }
        </div>
      </div>

      <div class="toolbar">
        <div class="input-wrap grow"><span class="lead"><ui-icon name="search" [size]="17" /></span>
          <input class="input" [placeholder]="'Search name, subdomain or email' | t" [ngModel]="q()" (ngModelChange)="q.set($event); page.set(1)"></div>
        <div class="seg">
          <button [class.on]="status() === ''" (click)="status.set(''); page.set(1)">{{ 'All' | t }}</button>
          <button [class.on]="status() === '1'" (click)="status.set('1'); page.set(1)">{{ 'Active' | t }}</button>
          <button [class.on]="status() === '2'" (click)="status.set('2'); page.set(1)">{{ 'Inactive' | t }}</button>
        </div>
        <select class="select" style="width:auto" [ngModel]="plan()" (ngModelChange)="plan.set($event); page.set(1)">
          <option value="">{{ 'Any plan' | t }}</option>
          @for (p of plans(); track p) { <option [value]="p">{{ p | t }}</option> }
        </select>
        @if (hasFilters()) { <button class="btn sm ghost" (click)="clear()"><ui-icon name="x" [size]="14" />{{ 'Clear filters' | t }}</button> }
        <span class="muted">{{ (filtered().length === 1 ? '{n} center' : '{n} centers') | t:{ n: filtered().length } }}</span>
      </div>

      <div class="grid stagger">
        @if (loading()) { <div class="skeleton" style="height:230px;border-radius:18px"></div> }
        @for (t of pageItems(); track t.id) {
          <article class="card t" [class.ro]="!auth.isRoot()" (click)="edit(t)">
            <header><span class="logo"><ui-icon name="building" [size]="24" /></span>
              <div class="grow"><h3>{{ t.name }}</h3><small class="mono muted">{{ t.subdomain }}</small></div>
              <span class="chip" [class.ok]="t.status === 1" [class.dim]="t.status !== 1"><span class="dot"></span>{{ t.status === 1 ? ('Active' | t) : ('Inactive' | t) }}</span></header>
            <div class="stats">
              <div><b>{{ branchesIn(t) }}</b><small>{{ 'Branches' | t }}</small></div>
              <div><b>{{ usersIn(t) }}<i class="muted"> / {{ t.maxUsers }}</i></b><small>{{ 'Seats used' | t }}</small></div>
              <div><b>{{ (t.subscriptionPlan || '—') | t }}</b><small>{{ 'Plan' | t }}</small></div>
            </div>
            <div class="seats"><span [style.width.%]="seatPct(t)"></span></div>
            <footer class="muted"><ui-icon name="mail" [size]="14" />{{ t.contactEmail }}</footer>
          </article>
        }
      </div>
      @if (!loading() && filtered().length === 0) { <div class="card"><ui-empty icon="building" [title]="(tenants().length ? 'No one matches' : 'No tenants visible') | t" [text]="(tenants().length ? 'Try a different search or clear the filters.' : 'Nothing to show here yet.') | t" /></div> }
      @if (filtered().length > size) { <ui-pager [page]="page()" [pageSize]="size" [total]="filtered().length" (go)="page.set($event)" /> }
    </div>

    @if (drawer(); as d) {
      @if (d.mode === 'edit') {
        <ui-drawer [title]="d.tenant!.name" [subtitle]="auth.isRoot() ? ('Edit this center' | t) : ('Organization details' | t)" (closed)="drawer.set(null)">
          <div class="field"><label>{{ 'Name' | t }}</label><input class="input" [(ngModel)]="f.name" [disabled]="!auth.isRoot()"></div>
          <div class="field"><label>{{ 'Subdomain' | t }}</label><input class="input mono" [(ngModel)]="f.subdomain" [disabled]="!auth.isRoot()">@if (auth.isRoot()) { <span class="hint">{{ 'Used to identify this center. Change with care.' | t }}</span> }</div>
          <div class="field"><label>{{ 'Contact email' | t }}</label><input class="input" type="email" [(ngModel)]="f.contactEmail" [disabled]="!auth.isRoot()"></div>
          @if (!auth.isRoot()) { <p class="hint">{{ 'Only the platform Root can change organization details.' | t }}</p> }
          @if (err()) { <div class="err"><ui-icon name="alert" [size]="16" />{{ err() }}</div> }
          <div footer><button class="btn" (click)="drawer.set(null)">{{ auth.isRoot() ? ('Cancel' | t) : ('Close' | t) }}</button>
            @if (auth.isRoot()) { <button class="btn primary" (click)="save()" [disabled]="busy()">{{ 'Save changes' | t }}</button> }</div>
        </ui-drawer>
      } @else {
        <ui-drawer [title]="'New center' | t" [subtitle]="'Creates the tenant and its owner account' | t" (closed)="drawer.set(null)">
          <div class="field"><label>{{ 'Center name' | t }}</label><input class="input" [(ngModel)]="n.name" placeholder="Dragon Taekwondo Academy"></div>
          <div class="grid-2">
            <div class="field"><label>{{ 'Owner username' | t }}</label><input class="input" [(ngModel)]="n.username" placeholder="jane.doe" autocomplete="off"></div>
            <div class="field"><label>{{ 'Phone' | t }} <span class="hint">{{ 'optional' | t }}</span></label><ui-phone-input [(value)]="n.phone" /></div>
          </div>
          <div class="field"><label>{{ 'Owner email' | t }}</label><input class="input" type="email" [(ngModel)]="n.email" placeholder="owner@dojo.com" autocomplete="off"></div>
          <div class="field"><label>{{ 'Temporary password' | t }} <button type="button" class="btn sm ghost" (click)="gen()"><ui-icon name="sparkle" [size]="14" />{{ 'Generate' | t }}</button></label>
            <div class="input-wrap"><span class="lead"><ui-icon name="key" [size]="17" /></span><input class="input mono" [(ngModel)]="n.password" autocomplete="off" [placeholder]="'At least 8 characters' | t"></div>
            <span class="hint">{{ 'Needs upper & lower case, a number and a symbol. Share it with the owner securely.' | t }}</span></div>
          <div class="field"><label>{{ 'First branch' | t }} <span class="hint">{{ 'optional' | t }}</span></label><input class="input" [(ngModel)]="n.branch" placeholder="Main branch"></div>
          @if (err()) { <div class="err"><ui-icon name="alert" [size]="16" />{{ err() }}</div> }
          <div footer><button class="btn" (click)="drawer.set(null)">{{ 'Cancel' | t }}</button>
            <button class="btn primary" (click)="create()" [disabled]="busy()">@if (busy()) { <span class="spinner"></span> } Create center</button></div>
        </ui-drawer>
      }
    }`,
  styles: [`
    .toolbar { display: flex; flex-wrap: wrap; align-items: center; gap: 12px; margin-bottom: 18px; } .toolbar .input-wrap { min-width: 240px; max-width: 380px; }
    .seg { display: inline-flex; padding: 4px; gap: 2px; border-radius: 12px; background: var(--input-bg); border: 1px solid var(--border); }
    .seg button { border: 0; background: transparent; padding: 7px 12px; border-radius: 9px; font-weight: 600; font-size: 12.5px; color: var(--text-2); cursor: pointer; } .seg button.on { background: var(--surface-3); color: var(--text); }
    .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(360px, 1fr)); gap: 16px; }
    .t { padding: 22px; display: flex; flex-direction: column; gap: 18px; cursor: pointer; transition: transform .25s var(--ease), border-color .25s; } .t:hover { transform: translateY(-3px); border-color: rgba(192,52,63,.5); }
    .t header { display: flex; align-items: center; gap: 14px; } h3 { font-size: 18px; }
    .logo { width: 52px; height: 52px; border-radius: 17px; display: grid; place-items: center; color: #fff; background: linear-gradient(145deg, var(--brand-400), var(--brand-600)); box-shadow: 0 12px 24px -12px var(--brand-glow); }
    .stats { display: grid; grid-template-columns: repeat(3, 1fr); gap: 10px; } .stats div { padding: 12px; border-radius: 14px; background: var(--surface-2); border: 1px solid var(--border); display: flex; flex-direction: column; }
    .stats b { font-family: var(--font-display); font-size: 20px; } .stats i { font-size: 13px; font-style: normal; font-weight: 500; } .stats small { color: var(--muted); font-size: 12px; }
    .seats { height: 6px; border-radius: 6px; background: var(--surface-3); overflow: hidden; } .seats span { display: block; height: 100%; background: linear-gradient(90deg, var(--brand), var(--brand-400)); border-radius: 6px; }
    footer { display: flex; align-items: center; gap: 8px; font-size: 13px; }
    .err { display: flex; gap: 10px; align-items: center; padding: 11px 14px; border-radius: 12px; background: rgba(229,72,77,.1); color: #ff7b83; border: 1px solid rgba(229,72,77,.3); font-size: 13px; }`],
})
export class TenantsComponent {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  readonly auth = inject(AuthService);
  readonly store = inject(StoreService);
  readonly tenants = signal<Tenant[]>([]);
  readonly loading = signal(true);
  readonly size = 12;
  readonly page = signal(1);
  readonly q = signal('');
  readonly status = signal('');
  readonly plan = signal('');
  readonly plans = computed(() => [...new Set(this.tenants().map(t => t.subscriptionPlan).filter((x): x is string => !!x))].sort());
  readonly hasFilters = computed(() => !!(this.q() || this.status() || this.plan()));
  readonly filtered = computed(() => {
    const q = this.q().trim().toLowerCase(), st = this.status(), pl = this.plan();
    return this.tenants().filter(t => (!q || [t.name, t.subdomain, t.contactEmail].some(x => (x ?? '').toLowerCase().includes(q))) && (!st || String(t.status) === st) && (!pl || t.subscriptionPlan === pl));
  });
  readonly pageItems = computed(() => this.filtered().slice((this.page() - 1) * this.size, this.page() * this.size));
  clear() { this.q.set(''); this.status.set(''); this.plan.set(''); this.page.set(1); }
  readonly drawer = signal<{ mode: 'edit' | 'new'; tenant?: Tenant } | null>(null);
  readonly busy = signal(false);
  readonly err = signal('');
  f = { name: '', subdomain: '', contactEmail: '' };
  n = { name: '', username: '', phone: '', email: '', password: '', branch: '' };

  constructor() { void this.load(); void this.store.loadUsers(); void this.store.loadBranches(); }

  branchesIn(t: Tenant): number { return this.store.branches().filter(b => b.tenantId === t.id).length; }
  usersIn(t: Tenant): number { return this.store.users().filter(u => u.tenantId === t.id).length; }
  seatPct(t: Tenant) { return Math.min(100, Math.round((this.usersIn(t) / Math.max(1, t.maxUsers)) * 100)); }

  async load() {
    this.loading.set(true);
    try {
      await this.store.loadTenants(true);
      this.tenants.set(this.store.tenants());
    } catch (e) { this.toast.error(tr('Could not load tenants'), errorMessage(e)); }
    finally { this.loading.set(false); }
  }

  edit(t: Tenant) { this.f = { name: t.name, subdomain: t.subdomain, contactEmail: t.contactEmail }; this.err.set(''); this.drawer.set({ mode: 'edit', tenant: t }); }
  openNew() { this.n = { name: '', username: '', phone: '', email: '', password: '', branch: '' }; this.err.set(''); this.drawer.set({ mode: 'new' }); }

  gen() {
    const pick = (s: string) => s[Math.floor(Math.random() * s.length)];
    const all = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789';
    let p = pick('ABCDEFGHJKLMNPQRSTUVWXYZ') + pick('abcdefghijkmnpqrstuvwxyz') + pick('23456789') + pick('!@#$%*?');
    while (p.length < 14) p += pick(all);
    this.n.password = p.split('').sort(() => Math.random() - 0.5).join('');
  }

  async save() {
    const t = this.drawer()?.tenant; if (!t) return;
    if (!this.f.name.trim() || !this.f.subdomain.trim()) return this.err.set(tr('Name and subdomain are required.'));
    this.busy.set(true); this.err.set('');
    try { await this.api.updateTenant(t.id, { name: this.f.name.trim(), subdomain: this.f.subdomain.trim(), contactEmail: this.f.contactEmail.trim() });
      this.toast.ok(tr('Center updated'), this.f.name); this.drawer.set(null); await this.load(); }
    catch (e) { this.err.set(errorMessage(e)); }
    finally { this.busy.set(false); }
  }

  async create() {
    this.err.set('');
    const n = this.n;
    if (n.name.trim().length < 2) return this.err.set(tr('Give the center a name.'));
    if (n.username.trim().length < 3) return this.err.set(tr('Owner username must be at least 3 characters.'));
    if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(n.email.trim())) return this.err.set(tr('Enter a valid owner email.'));
    if (n.password.length < 8) return this.err.set(tr('Password must be at least 8 characters.'));
    this.busy.set(true);
    try {
      await this.api.createCenter({ name: n.name.trim(), contactEmail: n.email.trim(), owner: { username: n.username.trim(), phoneNumber: n.phone.trim(), password: n.password }, firstBranch: n.branch });
      this.toast.ok(tr('Center created'), tr('{name} is ready for {owner}.', { name: n.name.trim(), owner: n.username.trim() }));
      this.drawer.set(null);
      await Promise.all([this.load(), this.store.loadUsers(true), this.store.loadBranches(true)]);
    } catch (e) { this.err.set(errorMessage(e)); }
    finally { this.busy.set(false); }
  }
}
