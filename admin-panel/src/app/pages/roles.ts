import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ROLES } from '../core/models';
import { StoreService } from '../core/store.service';
import { AvatarComponent } from '../ui/bits';
import { IconComponent } from '../ui/icon';

interface Cap { label: string; hint?: string; owner: boolean | 'partial'; manager: boolean | 'partial'; coach: boolean; student: boolean; }

const CAPS: { group: string; items: Cap[] }[] = [
  { group: 'Identity', items: [
    { label: 'Sign in to this admin panel', owner: true, manager: false, coach: false, student: false },
    { label: 'Create, edit and delete users', hint: 'Including role changes', owner: true, manager: false, coach: false, student: false },
    { label: 'Create and remove branches', owner: true, manager: false, coach: false, student: false },
    { label: 'Edit branch details', hint: 'Managers: only branches they belong to', owner: true, manager: 'partial', coach: false, student: false },
    { label: 'Manage their own profile & password', owner: true, manager: true, coach: true, student: true },
  ]},
  { group: 'Dojo workspace', items: [
    { label: 'Students, families & classes', owner: true, manager: true, coach: false, student: false },
    { label: 'Checkout, invoices & payments', owner: true, manager: true, coach: false, student: false },
    { label: 'Finance & expenses', owner: true, manager: true, coach: false, student: false },
    { label: 'See every branch at once', hint: 'Without choosing a branch', owner: true, manager: false, coach: false, student: false },
    { label: 'Limited to assigned branches', owner: false, manager: true, coach: true, student: true },
  ]},
];

@Component({
  selector: 'app-roles',
  imports: [RouterLink, NgTemplateOutlet, IconComponent, AvatarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="page-head">
        <div><h1>Roles &amp; permissions</h1><p>Four roles shape what people can do. Assign or remove them per person from the Users page — changes take effect the next time that person signs in.</p></div>
        <a class="btn primary" routerLink="/users"><ui-icon name="users" [size]="16" />Manage assignments</a>
      </div>

      <div class="cards stagger">
        @for (r of roles; track r.id) {
          <article class="card role" [class]="r.tone">
            <header>
              <span class="ico"><ui-icon [name]="r.icon" [size]="22" /></span>
              <div><h3>{{ r.label }}</h3><small class="muted mono">{{ r.name }}</small></div>
              <span class="count">{{ store.byRole()[r.name]?.length ?? 0 }}</span>
            </header>
            <p>{{ r.blurb }}</p>
            <div class="people">
              @for (u of store.byRole()[r.name].slice(0, 5); track u.id) { <ui-avatar [name]="u.username" [size]="30" /> }
              @if ((store.byRole()[r.name]?.length ?? 0) > 5) { <span class="more">+{{ store.byRole()[r.name].length - 5 }}</span> }
              @if ((store.byRole()[r.name]?.length ?? 0) === 0) { <span class="muted hint">Nobody yet</span> }
              <span class="grow"></span>
              <a routerLink="/users" [queryParams]="{ role: r.name }" class="link">View <ui-icon name="chevron-right" [size]="14" /></a>
            </div>
          </article>
        }
      </div>

      <div class="card matrix">
        <div class="mh"><h3>What each role can do</h3><span class="muted">Based on the platform's current rules</span></div>
        <div class="table-wrap">
          <table class="table">
            <thead><tr><th>Capability</th>@for (r of roles; track r.id) { <th class="c">{{ r.label }}</th> }</tr></thead>
            @for (g of caps; track g.group) {
              <tbody>
                <tr class="gr"><td colspan="5">{{ g.group }}</td></tr>
                @for (c of g.items; track c.label) {
                  <tr>
                    <td><b>{{ c.label }}</b>@if (c.hint) { <small class="muted"> · {{ c.hint }}</small> }</td>
                    <td class="c"><ng-container *ngTemplateOutlet="mark; context: { v: c.owner }" /></td>
                    <td class="c"><ng-container *ngTemplateOutlet="mark; context: { v: c.manager }" /></td>
                    <td class="c"><ng-container *ngTemplateOutlet="mark; context: { v: c.coach }" /></td>
                    <td class="c"><ng-container *ngTemplateOutlet="mark; context: { v: c.student }" /></td>
                  </tr>
                }
              </tbody>
            }
          </table>
        </div>
      </div>
    </div>
    <ng-template #mark let-v="v">
      @if (v === true) { <span class="yes"><ui-icon name="check" [size]="14" [stroke]="3" /></span> }
      @else if (v === 'partial') { <span class="part" title="With limits">◐</span> }
      @else { <span class="no">—</span> }
    </ng-template>`,
  styles: [`
    .cards { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: 16px; margin-bottom: 20px; }
    .role { padding: 22px; display: flex; flex-direction: column; gap: 14px; position: relative; overflow: hidden; transition: transform .25s var(--ease); } .role:hover { transform: translateY(-3px); }
    .role::before { content: ''; position: absolute; inset: 0 0 auto 0; height: 3px; background: var(--c); }
    .role.brand { --c: var(--brand); } .role.info { --c: var(--info); } .role.ok { --c: var(--ok); } .role.warn { --c: var(--warn); }
    .role header { display: flex; align-items: center; gap: 14px; } .role h3 { font-size: 18px; }
    .ico { width: 46px; height: 46px; border-radius: 15px; display: grid; place-items: center; color: #fff; background: var(--c); box-shadow: 0 10px 22px -10px var(--c); }
    .count { margin-left: auto; font-family: var(--font-display); font-size: 30px; font-weight: 800; color: var(--c); }
    .role p { color: var(--text-2); min-height: 63px; }
    .people { display: flex; align-items: center; gap: 0; } .people ui-avatar { margin-left: -8px; } .people ui-avatar:first-child { margin-left: 0; }
    .people ui-avatar ::ng-deep .av { box-shadow: 0 0 0 2px var(--surface); }
    .more { margin-left: -8px; width: 30px; height: 30px; border-radius: 30%; display: grid; place-items: center; font-size: 11px; font-weight: 700; background: var(--surface-3); box-shadow: 0 0 0 2px var(--surface); }
    .link { display: inline-flex; align-items: center; color: var(--brand-400); font-size: 12.5px; font-weight: 600; }
    .mh { display: flex; justify-content: space-between; align-items: center; padding: 20px 22px 8px; flex-wrap: wrap; gap: 6px; } .mh h3 { font-size: 16px; }
    th.c, td.c { text-align: center; width: 110px; } .gr td { background: var(--surface-2); font-size: 11px; text-transform: uppercase; letter-spacing: .1em; font-weight: 700; color: var(--muted); padding: 10px 18px; }
    .yes { display: inline-grid; place-items: center; width: 24px; height: 24px; border-radius: 50%; background: rgba(47,182,124,.16); color: var(--ok); }
    .part { color: var(--warn); font-size: 17px; } .no { color: var(--muted); } small { font-size: 12px; }`],
})
export class RolesComponent {
  readonly store = inject(StoreService);
  readonly roles = ROLES;
  readonly caps = CAPS;
  constructor() { void this.store.loadUsers(); }
}
