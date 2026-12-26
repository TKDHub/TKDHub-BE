import { TranslatePipe, lang, tr } from '../core/i18n';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { ROLES } from '../core/models';
import { StoreService } from '../core/store.service';
import { ErrorLog } from '../core/models';
import { timeAgo } from '../core/util';
import { AvatarComponent, RoleChipComponent } from '../ui/bits';
import { CountComponent } from '../ui/count';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, IconComponent, AvatarComponent, RoleChipComponent, CountComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="page-head">
        <div>
          <h1>{{ greeting() }}{{ lang() === 'ar' ? '،' : ',' }} {{ shortName() }} 👋</h1>
          <p>@if (auth.isRoot()) { {{ 'Platform-wide view of every center.' | t }} } @else { {{ "Here's who has access to {x} today." | t:{ x: auth.session()?.tenant?.name ?? '' } }} }</p>
        </div>
        <div class="row">
          <button class="btn" (click)="reload()"><ui-icon name="refresh" [size]="16" />{{ 'Refresh' | t }}</button>
          <a class="btn primary" routerLink="/users" [queryParams]="{ new: 1 }"><ui-icon name="user-plus" [size]="16" />{{ 'Add user' | t }}</a>
        </div>
      </div>

      <div class="stats stagger">
        <a class="stat card" routerLink="/users">
          <span class="ico"><ui-icon name="users" /></span>
          <span class="n">@if (!store.loadedUsers()) { <i class="skeleton"></i> } @else { <ui-count [value]="store.usersTotal()" /> }</span>
          <span class="l">{{ 'Total users' | t }}</span>
          <span class="sub">{{ '{n} active' | t:{ n: store.activeUsers().length } }}</span>
        </a>
        <a class="stat card" routerLink="/branches">
          <span class="ico"><ui-icon name="branch" /></span>
          <span class="n">@if (!store.loadedBranches()) { <i class="skeleton"></i> } @else { <ui-count [value]="store.branches().length" /> }</span>
          <span class="l">{{ 'Branches' | t }}</span>
          <span class="sub">{{ '{n} enabled' | t:{ n: enabledBranches() } }}</span>
        </a>
        @if (auth.isRoot()) {
          <a class="stat card" routerLink="/tenants">
            <span class="ico"><ui-icon name="building" /></span>
            <span class="n">@if (!store.loadedTenants()) { <i class="skeleton"></i> } @else { <ui-count [value]="store.tenants().length" /> }</span>
            <span class="l">{{ 'Centers' | t }}</span>
            <span class="sub">{{ 'tenants on the platform' | t }}</span>
          </a>
          <a class="stat card" routerLink="/logs" [class.alert]="openErrors() > 0">
            <span class="ico"><ui-icon name="bug" /></span>
            <span class="n">@if (errorsLoading()) { <i class="skeleton"></i> } @else { <ui-count [value]="openErrors()" /> }</span>
            <span class="l">{{ 'Open errors' | t }}</span>
            <span class="sub">{{ (openErrors() === 0 ? 'All clear' : 'Need a look') | t }}</span>
          </a>
        } @else {
          <a class="stat card" routerLink="/roles">
            <span class="ico"><ui-icon name="shield-check" /></span>
            <span class="n">@if (!store.loadedUsers()) { <i class="skeleton"></i> } @else { <ui-count [value]="store.byRole()['SuberAdmin'].length + store.byRole()['Admin'].length" /> }</span>
            <span class="l">{{ 'Admins' | t }}</span>
            <span class="sub">{{ '{n} owner · {m} managers' | t:{ n: store.byRole()['SuberAdmin'].length, m: store.byRole()['Admin'].length } }}</span>
          </a>
          <a class="stat card" routerLink="/users">
            <span class="ico"><ui-icon name="award" /></span>
            <span class="n">@if (!store.loadedUsers()) { <i class="skeleton"></i> } @else { <ui-count [value]="store.byRole()['Coach'].length + store.byRole()['Student'].length" /> }</span>
            <span class="l">{{ 'Coaches & students' | t }}</span>
            <span class="sub">{{ '{n} coaches · {m} students' | t:{ n: store.byRole()['Coach'].length, m: store.byRole()['Student'].length } }}</span>
          </a>
        }
      </div>

      <div class="cols stagger">
        <section class="card">
          <header class="sh"><h3>{{ 'Access by role' | t }}</h3><a routerLink="/roles" class="link">{{ 'Manage roles' | t }} <ui-icon name="chevron-right" [size]="14" /></a></header>
          <div class="roles">
            @for (r of roles; track r.id) {
              <div class="rrow">
                <span class="chip" [class]="r.tone"><ui-icon [name]="r.icon" [size]="12" [stroke]="2.4" />{{ r.label | t }}</span>
                <div class="bar"><span [style.width.%]="pct(r.name)" [class]="r.tone"></span></div>
                <b>{{ store.byRole()[r.name]?.length ?? 0 }}</b>
              </div>
            }
          </div>
        </section>

        <section class="card">
          <header class="sh"><h3>{{ 'Newest people' | t }}</h3><a routerLink="/users" class="link">{{ 'All users' | t }} <ui-icon name="chevron-right" [size]="14" /></a></header>
          <div class="list">
            @for (u of recent(); track u.id) {
              <a class="item" routerLink="/users" [queryParams]="{ q: u.username }">
                <ui-avatar [name]="u.username" [size]="38" />
                <div class="grow"><b class="truncate">{{ u.username }}</b><small class="truncate muted">{{ u.email }}</small></div>
                <span class="row" style="gap:6px">@for (r of u.roles.slice(0, 2); track r) { <ui-role-chip [role]="r" /> }</span>
              </a>
            } @empty { <p class="muted pad">{{ store.loadedUsers() ? 'No users yet.' : 'Loading…' }}</p> }
          </div>
        </section>

        <section class="card wide">
          <header class="sh"><h3>{{ 'Branches' | t }}</h3><a routerLink="/branches" class="link">{{ 'Manage' | t }} <ui-icon name="chevron-right" [size]="14" /></a></header>
          <div class="bgrid">
            @for (b of store.branches().slice(0, 6); track b.id) {
              <a class="br" routerLink="/branches">
                <span class="pin"><ui-icon name="pin" [size]="18" /></span>
                <div class="grow"><b class="truncate">{{ b.name }}</b><small class="muted truncate">{{ b.addressCity || b.email }}</small></div>
                <span class="chip" [class.ok]="b.enabled" [class.dim]="!b.enabled"><span class="dot"></span>{{ store.membersOf(b.id).length }}</span>
              </a>
            } @empty { <p class="muted pad">{{ store.loadedBranches() ? 'No branches yet.' : 'Loading…' }}</p> }
          </div>
        </section>

        @if (auth.isRoot()) {
          <section class="card wide">
            <header class="sh"><h3>{{ 'Latest platform errors' | t }}</h3><a routerLink="/logs" class="link">{{ 'Error logs' | t }} <ui-icon name="chevron-right" [size]="14" /></a></header>
            <div class="list">
              @for (e of errors(); track e.id) {
                <a class="item" routerLink="/logs">
                  <span class="sev" [class.warn]="e.severity !== 'Error' && e.severity !== 'Critical'"><ui-icon name="alert" [size]="16" /></span>
                  <div class="grow"><b class="truncate">{{ e.message }}</b><small class="muted truncate">{{ e.requestMethod }} {{ e.requestPath }}</small></div>
                  <span class="muted nowrap">{{ ago(e.timestamp) }}</span>
                </a>
              } @empty { <p class="muted pad">{{ errorsLoading() ? 'Loading…' : 'No open errors. Nice.' }}</p> }
            </div>
          </section>
        }
      </div>
    </div>`,
  styles: [`
    .stats { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 16px; margin-bottom: 18px; }
    .stat { padding: 20px; display: grid; grid-template-columns: auto 1fr; gap: 2px 14px; align-items: center; transition: transform .25s var(--ease), border-color .25s; position: relative; overflow: hidden; }
    .stat:hover { transform: translateY(-3px); border-color: var(--border-strong); }
    .stat::after { content: ''; position: absolute; inset-inline-end: -30px; top: -30px; width: 110px; height: 110px; border-radius: 50%; background: radial-gradient(circle, rgba(192,52,63,.16), transparent 70%); }
    .ico { grid-row: span 3; width: 48px; height: 48px; border-radius: 15px; display: grid; place-items: center; background: rgba(192,52,63,.13); color: var(--brand-400); border: 1px solid rgba(192,52,63,.26); }
    .n { font-family: var(--font-display); font-size: 34px; font-weight: 800; letter-spacing: -.03em; line-height: 1.05; min-height: 36px; } .n .skeleton { display: block; width: 64px; height: 30px; }
    .l { font-weight: 600; } .sub { color: var(--muted); font-size: 12.5px; }
    .stat.alert .ico { background: rgba(229,162,58,.13); color: var(--warn); border-color: rgba(229,162,58,.3); }
    .cols { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 16px; } .wide { grid-column: span 1; }
    .sh { display: flex; align-items: center; justify-content: space-between; padding: 20px 22px 6px; } .sh h3 { font-size: 16px; }
    .link { display: inline-flex; align-items: center; gap: 2px; color: var(--brand-400); font-size: 12.5px; font-weight: 600; } .link:hover { text-decoration: underline; }
    .roles { padding: 14px 22px 22px; display: grid; gap: 16px; }
    .rrow { display: grid; grid-template-columns: 110px 1fr 28px; gap: 14px; align-items: center; } .rrow b { text-align: end; }
    .bar { height: 8px; border-radius: 8px; background: var(--surface-3); overflow: hidden; }
    .bar span { display: block; height: 100%; border-radius: 8px; transition: width .8s var(--ease); background: var(--brand); }
    .bar span.info { background: var(--info); } .bar span.ok { background: var(--ok); } .bar span.warn { background: var(--warn); }
    .list { padding: 8px 10px 12px; display: grid; } .item { display: flex; align-items: center; gap: 12px; padding: 10px 12px; border-radius: 12px; transition: background .2s; }
    .item:hover { background: var(--row-hover); } .item .grow { display: flex; flex-direction: column; line-height: 1.3; } .item small { font-size: 12px; }
    .nowrap { white-space: nowrap; font-size: 12px; }
    .sev { width: 34px; height: 34px; border-radius: 11px; display: grid; place-items: center; background: rgba(229,72,77,.13); color: #ff6b75; flex: none; } .sev.warn { background: rgba(229,162,58,.13); color: var(--warn); }
    .bgrid { padding: 10px 14px 16px; display: grid; grid-template-columns: repeat(auto-fill, minmax(230px, 1fr)); gap: 10px; }
    .br { display: flex; align-items: center; gap: 12px; padding: 12px; border-radius: 14px; border: 1px solid var(--border); background: var(--surface-2); transition: all .2s; } .br:hover { border-color: var(--brand); transform: translateY(-2px); }
    .br .grow { display: flex; flex-direction: column; line-height: 1.3; min-width: 0; }
    .pin { width: 38px; height: 38px; border-radius: 12px; display: grid; place-items: center; background: var(--surface-3); color: var(--brand-400); flex: none; }
    @media (max-width: 1100px) { .stats { grid-template-columns: repeat(2, 1fr); } }
    @media (max-width: 800px) { .cols { grid-template-columns: 1fr; } .stats { grid-template-columns: 1fr 1fr; gap: 10px; } .n { font-size: 28px; } }`],
})
export class DashboardComponent {
  readonly lang = lang;
  readonly auth = inject(AuthService);
  readonly store = inject(StoreService);
  private readonly api = inject(ApiService);
  readonly roles = ROLES.filter(r => r.name !== 'Root' || this.auth.isRoot());
  readonly errors = signal<ErrorLog[]>([]);
  readonly openErrors = signal(0);
  readonly errorsLoading = signal(true);

  readonly recent = computed(() => this.store.users().slice(0, 6));
  readonly enabledBranches = computed(() => this.store.branches().filter(b => b.enabled).length);
  readonly shortName = computed(() => (this.auth.session()?.username ?? "").split("@")[0]);
  readonly greeting = computed(() => { const h = new Date().getHours(); return h < 12 ? tr('Good morning') : h < 18 ? tr('Good afternoon') : tr('Good evening'); });

  constructor() { void this.reload(); }

  ago = timeAgo;
  pct(role: string): number {
    const total = this.store.users().length || 1;
    return Math.round(((this.store.byRole()[role]?.length ?? 0) / total) * 100);
  }

  async reload(): Promise<void> {
    void this.store.loadUsers(true);
    void this.store.loadBranches(true);
    if (!this.auth.isRoot()) { this.errorsLoading.set(false); return; }
    void this.store.loadTenants(true);
    this.errorsLoading.set(true);
    try {
      const r = await this.api.searchErrorLogs({ page: 1, pageSize: 5, sortBy: 'Timestamp', sortDescending: true,
        filters: [{ column: 'IsResolved', operator: 1, value: 'false' }] });
      this.errors.set(r.items);
      this.openErrors.set(r.totalCount);
    } catch { this.errors.set([]); this.openErrors.set(0); }
    finally { this.errorsLoading.set(false); }
  }
}
