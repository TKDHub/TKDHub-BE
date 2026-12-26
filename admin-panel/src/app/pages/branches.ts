import { TranslatePipe, tr } from '../core/i18n';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, BranchInput } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ConfirmService } from '../core/confirm.service';
import { Branch } from '../core/models';
import { StoreService } from '../core/store.service';
import { ToastService } from '../core/toast.service';
import { errorMessage } from '../core/util';
import { AvatarComponent, EmptyComponent } from '../ui/bits';
import { IconComponent } from '../ui/icon';
import { DrawerComponent } from '../ui/overlays';
import { SearchSelectComponent } from '../ui/search-select';

const blank = (): BranchInput => ({ name: '', email: '', phoneNumber: '', enabled: true, addressCountry: '', addressState: '', addressCity: '', addressStreet: '', timeZone: 'UTC', currency: 'USD' });

@Component({
  selector: 'app-branches',
  imports: [FormsModule, IconComponent, AvatarComponent, EmptyComponent, DrawerComponent, SearchSelectComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="page-head">
        <div><h1>{{ 'Branches' | t }}</h1><p>{{ 'Each dojo location. People are given access to branches from their user profile.' | t }}</p></div>
        <button class="btn primary" (click)="openNew()"><ui-icon name="plus" [size]="16" />{{ 'New branch' | t }}</button>
      </div>

      <div class="input-wrap" style="max-width:360px;margin-bottom:18px"><span class="lead"><ui-icon name="search" [size]="17" /></span>
        <input class="input" [placeholder]="'Search branches' | t" [ngModel]="q()" (ngModelChange)="q.set($event)"></div>

      <div class="grid stagger">
        @if (!store.loadedBranches()) { @for (i of [1,2,3]; track i) { <div class="skeleton" style="height:210px;border-radius:18px"></div> } }
        @for (b of list(); track b.id) {
          <article class="card br" (click)="edit(b)">
            <header>
              <span class="pin"><ui-icon name="building" [size]="22" /></span>
              <div class="grow"><h3 class="truncate">{{ b.name }}</h3><small class="muted truncate">{{ place(b) }}</small>@if (auth.isRoot()) { <small class="center"><ui-icon name="building" [size]="11" />{{ store.tenantName(b.tenantId) }}</small> }</div>
              <span class="chip" [class.ok]="b.enabled" [class.dim]="!b.enabled"><span class="dot"></span>{{ b.enabled ? ('Open' | t) : 'Disabled' }}</span>
            </header>
            <div class="meta">
              <span><ui-icon name="mail" [size]="14" />{{ b.email }}</span>
              @if (b.phoneNumber) { <span><ui-icon name="phone" [size]="14" />{{ b.phoneNumber }}</span> }
              <span><ui-icon name="clock" [size]="14" />{{ b.timeZone || 'UTC' }} · {{ b.currency || '—' }}</span>
            </div>
            <footer>
              <div class="faces">
                @for (u of store.membersOf(b.id).slice(0, 4); track u.id) { <ui-avatar [name]="u.username" [size]="28" /> }
                @if (store.membersOf(b.id).length > 4) { <span class="more">+{{ store.membersOf(b.id).length - 4 }}</span> }
              </div>
              <span class="muted">{{ (store.membersOf(b.id).length === 1 ? '{n} person' : '{n} people') | t:{ n: store.membersOf(b.id).length } }}</span>
            </footer>
          </article>
        }
      </div>
      @if (store.loadedBranches() && list().length === 0) {
        <div class="card"><ui-empty icon="branch" [title]="'No branches' | t" [text]="'Create your first branch so you can give managers and staff access to it.' | t"><button class="btn primary" (click)="openNew()">{{ 'New branch' | t }}</button></ui-empty></div>
      }
    </div>

    @if (drawer(); as d) {
      <ui-drawer [title]="d.branch ? d.branch.name : ('New branch' | t)" [subtitle]="d.branch ? ('Edit location details' | t) : ('Add a dojo location' | t)" (closed)="drawer.set(null)">
        @if (auth.isRoot() && !d.branch) {
          <div class="field"><label>{{ 'Center' | t }}</label><ui-search-select [options]="tenantOptions()" [placeholder]="'Choose a center' | t" [searchPlaceholder]="'Search centers…' | t" [value]="tenantId" (valueChange)="tenantId = $event" /></div>
        }
        <div class="field"><label>{{ 'Branch name' | t }}</label><input class="input" [(ngModel)]="f.name" placeholder="Downtown dojo"></div>
        <div class="grid-2">
          <div class="field"><label>{{ 'Email' | t }}</label><input class="input" type="email" [(ngModel)]="f.email" placeholder="downtown@dojo.com"></div>
          <div class="field"><label>{{ 'Phone' | t }}</label><input class="input" [(ngModel)]="f.phoneNumber" placeholder="+1 555 0100"></div>
        </div>
        <div class="field"><label>{{ 'Street' | t }}</label><input class="input" [(ngModel)]="f.addressStreet" placeholder="12 Dragon Road"></div>
        <div class="grid-2">
          <div class="field"><label>{{ 'City' | t }}</label><input class="input" [(ngModel)]="f.addressCity"></div>
          <div class="field"><label>{{ 'State / region' | t }}</label><input class="input" [(ngModel)]="f.addressState"></div>
          <div class="field"><label>{{ 'Country' | t }}</label><input class="input" [(ngModel)]="f.addressCountry"></div>
          <div class="field"><label>{{ 'Currency' | t }}</label><input class="input" [(ngModel)]="f.currency" placeholder="USD" maxlength="3" style="text-transform:uppercase"></div>
        </div>
        <div class="field"><label>{{ 'Time zone' | t }}</label><input class="input" [(ngModel)]="f.timeZone" placeholder="Asia/Amman" list="tz"><datalist id="tz">@for (z of zones; track z) { <option [value]="z"></option> }</datalist></div>
        <div class="row card pad" style="justify-content:space-between"><div><b>{{ 'Open for business' | t }}</b><p class="hint">{{ 'Disabled branches can\\'t be used for new activity.' | t }}</p></div>
          <button type="button" class="switch" [class.on]="f.enabled" (click)="f.enabled = !f.enabled" role="switch" [attr.aria-checked]="f.enabled"></button></div>
        @if (d.branch) { <button class="btn danger" (click)="remove(d.branch)"><ui-icon name="trash" [size]="16" />{{ 'Delete branch' | t }}</button> }
        @if (err()) { <div class="err"><ui-icon name="alert" [size]="16" />{{ err() }}</div> }
        <div footer><button class="btn" (click)="drawer.set(null)">{{ 'Cancel' | t }}</button>
          <button class="btn primary" (click)="save()" [disabled]="busy()">@if (busy()) { <span class="spinner"></span> } {{ d.branch ? ('Save changes' | t) : 'Create branch' }}</button></div>
      </ui-drawer>
    }`,
  styles: [`
    .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(320px, 1fr)); gap: 16px; }
    .br { padding: 20px; display: flex; flex-direction: column; gap: 16px; cursor: pointer; transition: transform .25s var(--ease), border-color .25s, box-shadow .25s; }
    .br:hover { transform: translateY(-4px); border-color: rgba(192,52,63,.5); box-shadow: 0 24px 44px -24px var(--brand-glow); }
    .br header { display: flex; align-items: center; gap: 14px; } h3 { font-size: 17px; } small { font-size: 12.5px; }
    .pin { width: 46px; height: 46px; border-radius: 15px; display: grid; place-items: center; background: linear-gradient(145deg, rgba(192,52,63,.22), rgba(192,52,63,.06)); color: var(--brand-400); border: 1px solid rgba(192,52,63,.28); flex: none; }
    .center { display: flex; align-items: center; gap: 5px; color: var(--brand-400); font-size: 11.5px; margin-top: 2px; }
    .meta { display: grid; gap: 8px; color: var(--text-2); font-size: 13px; } .meta span { display: flex; align-items: center; gap: 10px; min-width: 0; } .meta ui-icon { color: var(--muted); }
    footer { display: flex; justify-content: space-between; align-items: center; padding-top: 14px; border-top: 1px solid var(--border); font-size: 12.5px; }
    .faces { display: flex; } .faces ui-avatar { margin-inline-start: -7px; } .faces ui-avatar:first-child { margin-inline-start: 0; } .faces ui-avatar ::ng-deep .av { box-shadow: 0 0 0 2px var(--surface); }
    .more { margin-inline-start: -7px; width: 28px; height: 28px; border-radius: 30%; display: grid; place-items: center; font-size: 10.5px; font-weight: 700; background: var(--surface-3); box-shadow: 0 0 0 2px var(--surface); }
    .err { display: flex; gap: 10px; align-items: center; padding: 11px 14px; border-radius: 12px; background: rgba(229,72,77,.1); color: #ff7b83; border: 1px solid rgba(229,72,77,.3); font-size: 13px; }`],
})
export class BranchesComponent {
  readonly store = inject(StoreService);
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmService);
  readonly auth = inject(AuthService);
  tenantId = '';
  readonly tenantOptions = computed(() => this.store.tenants().map(t => ({ id: t.id, label: t.name, hint: t.subdomain })));

  readonly q = signal('');
  readonly drawer = signal<{ branch?: Branch } | null>(null);
  readonly busy = signal(false);
  readonly err = signal('');
  f: BranchInput = blank();
  readonly zones = ['UTC', 'Asia/Amman', 'Asia/Dubai', 'Asia/Riyadh', 'Europe/London', 'Europe/Berlin', 'America/New_York', 'America/Chicago', 'America/Los_Angeles', 'Australia/Sydney'];

  readonly list = computed(() => {
    const q = this.q().trim().toLowerCase();
    return this.store.branches().filter(b => !q || [b.name, b.email, b.addressCity, b.addressCountry].some(x => (x ?? '').toLowerCase().includes(q)));
  });

  constructor() {
    void this.store.loadBranches(); void this.store.loadUsers();
    if (this.auth.isRoot()) void this.store.loadTenants().then(() => { if (!this.tenantId) this.tenantId = this.store.tenants()[0]?.id ?? ''; });
  }

  place(b: Branch) { return [b.addressStreet, b.addressCity, b.addressCountry].filter(x => x).join(', ') || tr('No address yet'); }
  openNew() { this.f = blank(); this.tenantId = this.store.tenants()[0]?.id ?? ''; this.err.set(''); this.drawer.set({}); }
  edit(b: Branch) { this.f = { ...blank(), ...b, phoneNumber: b.phoneNumber ?? '', addressStreet: b.addressStreet ?? '', addressCity: b.addressCity ?? '', addressState: b.addressState ?? '', addressCountry: b.addressCountry ?? '', timeZone: b.timeZone ?? 'UTC', currency: b.currency ?? 'USD' }; this.err.set(''); this.drawer.set({ branch: b }); }

  async save() {
    this.err.set('');
    if (!this.f.name.trim()) return this.err.set(tr('Give the branch a name.'));
    if (this.auth.isRoot() && !this.drawer()?.branch && !this.tenantId) return this.err.set(tr('Choose the center for this branch.'));
    if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(this.f.email.trim())) return this.err.set(tr('Enter a valid branch email.'));
    this.busy.set(true);
    const { tenantId: _t, ...rest } = this.f as BranchInput & { tenantId?: string };
    const body: BranchInput = { ...rest, name: this.f.name.trim(), email: this.f.email.trim(), currency: (this.f.currency ?? '').toUpperCase() };
    try {
      const existing = this.drawer()?.branch;
      if (existing) await this.api.updateBranch(existing.id, body, existing.tenantId);
      else await this.api.createBranch(body, this.auth.isRoot() ? this.tenantId : undefined);
      this.toast.ok(existing ? tr('Branch updated') : tr('Branch created'), body.name);
      await this.store.loadBranches(true);
      this.drawer.set(null);
    } catch (e) { this.err.set(errorMessage(e)); }
    finally { this.busy.set(false); }
  }

  async remove(b: Branch) {
    const n = this.store.membersOf(b.id).length;
    const ok = await this.confirm.ask({ title: tr('Delete {name}?', { name: b.name }), text: n ? tr(n === 1 ? '{n} person has access to this branch. They will lose it.' : '{n} people have access to this branch. They will lose it.', { n }) : tr('This branch will be removed.'), confirmLabel: tr('Delete branch'), danger: true });
    if (!ok) return;
    try {
      await this.api.deleteBranch(b.id);
      this.toast.ok(tr('Branch deleted'), b.name);
      await Promise.all([this.store.loadBranches(true), this.store.loadUsers(true)]);
      this.drawer.set(null);
    } catch (e) { this.toast.error(tr('Could not delete'), errorMessage(e)); }
  }
}
