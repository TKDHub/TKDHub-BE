import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Tenant } from '../core/models';
import { StoreService } from '../core/store.service';
import { ToastService } from '../core/toast.service';
import { errorMessage } from '../core/util';
import { EmptyComponent } from '../ui/bits';
import { IconComponent } from '../ui/icon';
import { DrawerComponent } from '../ui/overlays';

@Component({
  selector: 'app-tenants',
  imports: [FormsModule, IconComponent, EmptyComponent, DrawerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="page-head"><div><h1>Organization</h1><p>Your organization on the Identity service, with its seats and contact details.</p></div>
        <button class="btn" (click)="load()"><ui-icon name="refresh" [size]="16" />Refresh</button></div>

      <div class="grid stagger">
        @if (loading()) { <div class="skeleton" style="height:230px;border-radius:18px"></div> }
        @for (t of tenants(); track t.id) {
          <article class="card t" (click)="edit(t)">
            <header><span class="logo"><ui-icon name="building" [size]="24" /></span>
              <div class="grow"><h3>{{ t.name }}</h3><small class="mono muted">{{ t.subdomain }}</small></div>
              <span class="chip" [class.ok]="t.status === 1" [class.dim]="t.status !== 1"><span class="dot"></span>{{ t.status === 1 ? 'Active' : 'Inactive' }}</span></header>
            <div class="stats">
              <div><b>{{ t.branches.length }}</b><small>Branches</small></div>
              <div><b>{{ store.usersTotal() || '—' }}<i class="muted"> / {{ t.maxUsers }}</i></b><small>Seats used</small></div>
              <div><b>{{ t.subscriptionPlan || '—' }}</b><small>Plan</small></div>
            </div>
            <div class="seats"><span [style.width.%]="seatPct(t)"></span></div>
            <footer class="muted"><ui-icon name="mail" [size]="14" />{{ t.contactEmail }}</footer>
          </article>
        }
      </div>
      @if (!loading() && tenants().length === 0) { <div class="card"><ui-empty icon="building" title="No tenants visible" text="This account can't see any tenants." /></div> }
    </div>

    @if (drawer(); as t) {
      <ui-drawer [title]="t.name" subtitle="Organization details" (closed)="drawer.set(null)">
        <div class="field"><label>Name</label><input class="input" [(ngModel)]="f.name"></div>
        <div class="field"><label>Subdomain</label><input class="input mono" [(ngModel)]="f.subdomain"><span class="hint">Used to identify this organization. Change with care.</span></div>
        <div class="field"><label>Contact email</label><input class="input" type="email" [(ngModel)]="f.contactEmail"></div>
        @if (err()) { <div class="err"><ui-icon name="alert" [size]="16" />{{ err() }}</div> }
        <div footer><button class="btn" (click)="drawer.set(null)">Cancel</button><button class="btn primary" (click)="save()" [disabled]="busy()">Save changes</button></div>
      </ui-drawer>
    }`,
  styles: [`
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
  private readonly auth = inject(AuthService);
  readonly store = inject(StoreService);
  readonly tenants = signal<Tenant[]>([]);
  readonly loading = signal(true);
  readonly drawer = signal<Tenant | null>(null);
  readonly busy = signal(false);
  readonly err = signal('');
  f = { name: '', subdomain: '', contactEmail: '' };

  constructor() { void this.load(); void this.store.loadUsers(); }

  seatPct(t: Tenant) { return Math.min(100, Math.round((this.store.usersTotal() / Math.max(1, t.maxUsers)) * 100)); }

  async load() {
    this.loading.set(true);
    try { // The service lists every tenant; an owner should only ever see and edit their own.
      const mine = this.auth.session()?.tenant.id;
      this.tenants.set((await this.api.searchTenants({ page: 1, pageSize: 100, sortBy: 'Name' })).items.filter(t => t.id === mine)); }
    catch (e) { this.toast.error('Could not load tenants', errorMessage(e)); }
    finally { this.loading.set(false); }
  }

  edit(t: Tenant) { this.f = { name: t.name, subdomain: t.subdomain, contactEmail: t.contactEmail }; this.err.set(''); this.drawer.set(t); }

  async save() {
    const t = this.drawer(); if (!t) return;
    if (!this.f.name.trim() || !this.f.subdomain.trim()) return this.err.set('Name and subdomain are required.');
    this.busy.set(true); this.err.set('');
    try { await this.api.updateTenant(t.id, { name: this.f.name.trim(), subdomain: this.f.subdomain.trim(), contactEmail: this.f.contactEmail.trim() });
      this.toast.ok('Tenant updated', this.f.name); this.drawer.set(null); await this.load(); }
    catch (e) { this.err.set(errorMessage(e)); }
    finally { this.busy.set(false); }
  }
}
