import { TranslatePipe, tr } from '../core/i18n';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ConfirmService } from '../core/confirm.service';
import { ROLES, UserProfile, roleByName } from '../core/models';
import { StoreService } from '../core/store.service';
import { ToastService } from '../core/toast.service';
import { errorMessage, timeAgo } from '../core/util';
import { AvatarComponent, EmptyComponent, PagerComponent, RoleChipComponent } from '../ui/bits';
import { IconComponent } from '../ui/icon';
import { DrawerComponent } from '../ui/overlays';
import { PhoneInputComponent } from '../ui/phone-input';
import { SearchSelectComponent } from '../ui/search-select';
import { BranchPickerComponent, RolePickerComponent } from '../ui/pickers';

const PAGE = 12;

@Component({
  selector: 'app-users',
  imports: [FormsModule, IconComponent, AvatarComponent, RoleChipComponent, EmptyComponent, PagerComponent, DrawerComponent, RolePickerComponent, BranchPickerComponent, SearchSelectComponent, PhoneInputComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="page-head">
        <div><h1>{{ 'Users' | t }}</h1><p>{{ 'Everyone with an account in your center. Open a person to change their roles, branches and status.' | t }}</p></div>
        <button class="btn primary" (click)="openNew()"><ui-icon name="user-plus" [size]="16" />{{ 'Add user' | t }}</button>
      </div>

      <div class="card">
        <div class="toolbar">
          <div class="input-wrap grow" style="max-width:380px"><span class="lead"><ui-icon name="search" [size]="17" /></span>
            <input class="input" [placeholder]="'Search name, email or phone' | t" [ngModel]="q()" (ngModelChange)="q.set($event); page.set(1)"></div>
          <div class="seg">
            <button [class.on]="role() === ''" (click)="setRole('')">{{ 'All' | t }}</button>
            @for (r of roles; track r.id) { <button [class.on]="role() === r.name" (click)="setRole(r.name)">{{ r.label | t }}</button> }
          </div>
          @if (auth.isRoot()) {
            <ui-search-select style="width:220px" [options]="tenantOptions()" [emptyLabel]="'All centers' | t" [searchPlaceholder]="'Search centers…' | t" [value]="tenantFilter()" (valueChange)="tenantFilter.set($event); page.set(1)" />
          }
          <select class="select" style="width:auto" [ngModel]="status()" (ngModelChange)="status.set($event); page.set(1)">
            <option value="">{{ 'Any status' | t }}</option><option value="1">{{ 'Active' | t }}</option><option value="2">{{ 'Inactive' | t }}</option>
          </select>
        </div>

        <div class="table-wrap">
          <table class="table">
            <thead><tr><th>{{ 'Person' | t }}</th>@if (auth.isRoot()) { <th>{{ 'Center' | t }}</th> }<th>{{ 'Roles' | t }}</th><th>{{ 'Branches' | t }}</th><th>{{ 'Status' | t }}</th><th class="hide-md">{{ 'Last sign-in' | t }}</th><th></th></tr></thead>
            <tbody>
              @if (!store.loadedUsers()) {
                @for (i of [1,2,3,4,5]; track i) { <tr><td colspan="7"><div class="skeleton" style="height:40px"></div></td></tr> }
              }
              @for (u of pageItems(); track u.id) {
                <tr class="clickable" (click)="edit(u)">
                  <td><div class="row"><ui-avatar [name]="u.username" />
                    <div class="who"><b>{{ u.username }} @if (u.id === auth.session()?.userId) { <span class="chip brand" style="margin-inline-start:6px">{{ 'You' | t }}</span> }</b><small class="muted">{{ u.email }}</small></div></div></td>
                  @if (auth.isRoot()) { <td><span class="chip"><ui-icon name="building" [size]="11" />{{ store.tenantName(u.tenantId) }}</span></td> }
                  <td><div class="row wrap" style="gap:6px">@for (r of u.roles; track r) { <ui-role-chip [role]="r" /> } @empty { <span class="muted">—</span> }</div></td>
                  <td><div class="row wrap" style="gap:6px">
                    @for (b of u.branches.slice(0, 2); track b.id) { <span class="chip"><ui-icon name="pin" [size]="11" />{{ b.name }}</span> }
                    @if (u.branches.length > 2) { <span class="chip dim">+{{ u.branches.length - 2 }}</span> }
                    @if (u.branches.length === 0) { <span class="muted">{{ isOwner(u) ? ('All branches' | t) : '—' }}</span> }</div></td>
                  <td>@if (u.lockoutEnd && isLocked(u)) { <span class="chip warn"><span class="dot"></span>{{ 'Locked' | t }}</span> }
                    @else if (u.status === 1) { <span class="chip ok"><span class="dot"></span>{{ 'Active' | t }}</span> }
                    @else { <span class="chip dim"><span class="dot"></span>{{ 'Inactive' | t }}</span> }</td>
                  <td class="muted hide-md">{{ ago(u.lastLoginDate) }}</td>
                  <td class="right"><ui-icon name="chevron-right" [size]="16" /></td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        @if (store.loadedUsers() && filtered().length === 0) {
          <ui-empty icon="users" [title]="'No one matches' | t" [text]="'Try a different search or clear the filters.' | t" />
        }
        @if (filtered().length > 0) { <ui-pager [page]="page()" [pageSize]="size" [total]="filtered().length" (go)="page.set($event)" /> }
      </div>
    </div>

    @if (drawer(); as d) {
      <ui-drawer [title]="d.mode === 'new' ? ('Add a user' | t) : d.user!.username" [subtitle]="d.mode === 'new' ? ('They can sign in right away with the password you set.' | t) : d.user!.email" (closed)="close()">
        @if (d.mode === 'edit') {
          <div class="hero">
            <ui-avatar [name]="d.user!.username" [size]="64" />
            <div class="grow"><div class="row wrap" style="gap:6px">@for (r of d.user!.roles; track r) { <ui-role-chip [role]="r" /> }</div>
              <small class="muted">{{ 'Joined {a} · last sign-in {b}' | t:{ a: ago(d.user!.createdOn), b: ago(d.user!.lastLoginDate) } }}</small></div>
          </div>
        }

        <div class="grid-2">
          @if (d.mode === 'new' && auth.isRoot()) {
            <div class="field" style="grid-column: span 2"><label>{{ 'Center' | t }}</label>
              <ui-search-select [options]="tenantOptions()" [placeholder]="'Choose a center' | t" [searchPlaceholder]="'Search centers…' | t" [value]="f.tenantId" (valueChange)="f.tenantId = $event; f.branches = []" /></div>
          }
          @if (d.mode === 'new') {
            <div class="field"><label>{{ 'Username' | t }}</label><input class="input" [(ngModel)]="f.username" placeholder="jane.doe" autocomplete="off"></div>
          }
          <div class="field" [style.grid-column]="d.mode === 'new' ? 'auto' : 'span 2'"><label>{{ 'Email' | t }}</label><input class="input" type="email" [(ngModel)]="f.email" placeholder="jane@dojo.com" autocomplete="off"></div>
          <div class="field" [style.grid-column]="d.mode === 'new' ? 'span 2' : 'span 2'"><label>{{ 'Phone' | t }}</label><ui-phone-input [(value)]="f.phone" /></div>
        </div>

        @if (d.mode === 'new') {
          <div class="field"><label>{{ 'Temporary password' | t }} <button type="button" class="btn sm ghost" (click)="gen()"><ui-icon name="sparkle" [size]="14" />{{ 'Generate' | t }}</button></label>
            <div class="input-wrap"><span class="lead"><ui-icon name="key" [size]="17" /></span><input class="input mono" [(ngModel)]="f.password" [placeholder]="'At least 8 characters' | t" autocomplete="off"></div>
            <span class="hint">{{ 'Needs upper & lower case, a number and a symbol.' | t }}</span></div>
        }

        <div class="field"><label>{{ 'Roles' | t }}</label><ui-role-picker [(value)]="f.roles" [lockedIds]="selfLock()" [allowRoot]="auth.isRoot()" />
          @if (isSelf()) { <span class="hint">{{ 'You can\\'t remove your own owner role.' | t }}</span> }</div>

        <div class="field"><label>{{ 'Branch access' | t }}</label><ui-branch-picker [branches]="branchChoices()" [(value)]="f.branches" />
          <span class="hint">{{ 'Owners see every branch. Managers only work inside the branches ticked here.' | t }}</span></div>

        @if (d.mode === 'edit') {
          <div class="row card pad" style="justify-content:space-between">
            <div><b>{{ 'Account active' | t }}</b><p class="hint">{{ 'Inactive people can\\'t sign in.' | t }}</p></div>
            <button type="button" class="switch" [class.on]="f.active" [disabled]="isSelf()" (click)="f.active = !f.active" role="switch" [attr.aria-checked]="f.active"></button>
          </div>
          @if (!isSelf()) {
            <button class="btn danger" (click)="remove(d.user!)"><ui-icon name="trash" [size]="16" />{{ 'Delete this user' | t }}</button>
          }
        }

        @if (formError()) { <div class="err"><ui-icon name="alert" [size]="16" />{{ formError() }}</div> }

        <div footer>
          <button class="btn" (click)="close()">{{ 'Cancel' | t }}</button>
          <button class="btn primary" (click)="save()" [disabled]="busy()">@if (busy()) { <span class="spinner"></span> } {{ d.mode === 'new' ? ('Create user' | t) : ('Save changes' | t) }}</button>
        </div>
      </ui-drawer>
    }`,
  styles: [`
    .toolbar { display: flex; gap: 12px; flex-wrap: wrap; align-items: center; padding: 16px 18px; border-bottom: 1px solid var(--border); }
    .seg { display: inline-flex; padding: 4px; gap: 2px; border-radius: 12px; background: var(--input-bg); border: 1px solid var(--border); }
    .seg button { border: 0; background: transparent; padding: 7px 12px; border-radius: 9px; font-weight: 600; font-size: 12.5px; color: var(--text-2); cursor: pointer; transition: all .2s; }
    .seg button:hover { color: var(--text); } .seg button.on { background: var(--surface-3); color: var(--text); box-shadow: 0 1px 0 rgba(255,255,255,.06) inset, 0 4px 10px -4px rgba(0,0,0,.5); }
    tr.clickable { cursor: pointer; } .who { display: flex; flex-direction: column; line-height: 1.3; min-width: 0; } .who small { font-size: 12.5px; }
    .hero { display: flex; gap: 16px; align-items: center; padding: 16px; border-radius: 16px; background: linear-gradient(135deg, rgba(192,52,63,.12), transparent); border: 1px solid var(--border); }
    .err { display: flex; gap: 10px; align-items: center; padding: 11px 14px; border-radius: 12px; background: rgba(229,72,77,.1); color: #ff7b83; border: 1px solid rgba(229,72,77,.3); font-size: 13px; }`],
})
export class UsersComponent {
  readonly store = inject(StoreService);
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly roles = ROLES.filter(r => r.name !== 'Root' || this.auth.isRoot());
  readonly size = PAGE;
  readonly tenantFilter = signal('');
  readonly tenantOptions = computed(() => this.store.tenants().map(t => ({ id: t.id, label: t.name, hint: t.subdomain })));
  readonly q = signal('');
  readonly role = signal('');
  readonly status = signal('');
  readonly page = signal(1);

  readonly drawer = signal<{ mode: 'new' | 'edit'; user?: UserProfile } | null>(null);
  readonly busy = signal(false);
  readonly formError = signal('');
  f = this.blank();

  readonly filtered = computed(() => {
    const q = this.q().trim().toLowerCase();
    const role = this.role();
    const st = this.status();
    const tenant = this.tenantFilter();
    return this.store.users().filter(u =>
      (!tenant || u.tenantId === tenant) && (!q || u.username.toLowerCase().includes(q) || u.email.toLowerCase().includes(q) || (u.phoneNumber ?? '').toLowerCase().includes(q)) &&
      (!role || u.roles.includes(role)) && (!st || String(u.status) === st));
  });
  readonly pageItems = computed(() => this.filtered().slice((this.page() - 1) * PAGE, this.page() * PAGE));

  constructor() {
    void this.store.loadUsers();
    void this.store.loadBranches();
    if (this.auth.isRoot()) void this.store.loadTenants().then(() => { if (!this.f.tenantId) this.f.tenantId = this.store.tenants()[0]?.id ?? ''; });
    const qp = this.route.snapshot.queryParamMap;
    if (qp.get('q')) this.q.set(qp.get('q')!);
    if (qp.get('role')) this.role.set(qp.get('role')!);
    if (qp.get('new')) queueMicrotask(() => this.openNew());
  }

  ago = timeAgo;
  isOwner = (u: UserProfile) => u.roles.includes('SuberAdmin');
  isLocked = (u: UserProfile) => !!u.lockoutEnd && new Date(u.lockoutEnd).getTime() > Date.now();
  isSelf = () => this.drawer()?.user?.id === this.auth.session()?.userId;
  selfLock = () => (this.isSelf() ? [this.auth.isRoot() ? 5 : 1] : []);
  setRole(r: string) { this.role.set(r); this.page.set(1); }

  private blank() { return { tenantId: this.store.tenants()[0]?.id ?? '', username: '', email: '', phone: '', password: '', roles: [3] as number[], branches: [] as string[], active: true }; }

  /** Only branches of the center the user belongs to (or is being created in). */
  branchChoices() {
    const d = this.drawer();
    const tenant = d?.mode === 'edit' ? d.user!.tenantId : (this.auth.isRoot() ? this.f.tenantId : this.auth.session()?.tenant.id);
    return this.store.branches().filter(b => !tenant || b.tenantId === tenant);
  }

  openNew() { this.f = this.blank(); this.formError.set(''); this.drawer.set({ mode: 'new' }); }

  edit(u: UserProfile) {
    this.f = {
      username: u.username, email: u.email, phone: u.phoneNumber ?? '', password: '',
      tenantId: u.tenantId, roles: u.roles.map(r => roleByName(r)?.id).filter((x): x is number => !!x),
      branches: u.branches.map(b => b.id), active: u.status === 1,
    };
    this.formError.set('');
    this.drawer.set({ mode: 'edit', user: u });
  }

  close() { this.drawer.set(null); void this.router.navigate([], { queryParams: { new: null }, queryParamsHandling: 'merge' }); }

  gen() {
    const pick = (s: string) => s[Math.floor(Math.random() * s.length)];
    const all = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789';
    let p = pick('ABCDEFGHJKLMNPQRSTUVWXYZ') + pick('abcdefghijkmnpqrstuvwxyz') + pick('23456789') + pick('!@#$%*?');
    while (p.length < 14) p += pick(all);
    this.f.password = p.split('').sort(() => Math.random() - 0.5).join('');
  }

  async save() {
    const d = this.drawer(); if (!d) return;
    this.formError.set('');
    const email = this.f.email.trim();
    if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email)) return this.formError.set(tr('Enter a valid email address.'));
    if (this.f.roles.length === 0) return this.formError.set(tr('Pick at least one role.'));
    if (d.mode === 'new' && this.auth.isRoot() && !this.f.tenantId) return this.formError.set(tr('Choose the center this user belongs to.'));
    this.busy.set(true);
    try {
      if (d.mode === 'new') {
        if (this.f.username.trim().length < 3) { this.busy.set(false); return this.formError.set(tr('Username must be at least 3 characters.')); }
        if (this.f.password.length < 8) { this.busy.set(false); return this.formError.set(tr('Password must be at least 8 characters.')); }
        await this.api.createUser({ tenantId: this.auth.isRoot() ? this.f.tenantId : undefined, username: this.f.username.trim(), email, phoneNumber: this.f.phone.trim(), password: this.f.password, roles: this.f.roles, branchIds: this.f.branches });
        this.toast.ok(tr('User created'), tr('{name} can sign in now.', { name: this.f.username.trim() }));
      } else {
        const u = await this.api.updateUser(d.user!.id, { email, phoneNumber: this.f.phone.trim(), active: this.f.active, roles: this.f.roles, branchIds: this.f.branches });
        this.store.patchUser(u);
        this.toast.ok(tr('Changes saved'), tr('{name} was updated.', { name: u.username }));
      }
      await this.store.loadUsers(true);
      this.close();
    } catch (e) { this.formError.set(errorMessage(e)); }
    finally { this.busy.set(false); }
  }

  async remove(u: UserProfile) {
    const ok = await this.confirm.ask({ title: tr('Delete {name}?', { name: u.username }), text: tr('They will lose access immediately. This can\'t be undone from the panel.'), confirmLabel: tr('Delete user'), danger: true });
    if (!ok) return;
    try {
      await this.api.deleteUser(u.id);
      this.store.removeUser(u.id);
      this.toast.ok(tr('User deleted'), u.username);
      this.close();
    } catch (e) { this.toast.error(tr('Could not delete'), errorMessage(e)); }
  }
}
