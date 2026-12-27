import { TranslatePipe, tr } from '../core/i18n';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../core/api.service';
import { ErrorLog } from '../core/models';
import { ToastService } from '../core/toast.service';
import { errorMessage, timeAgo } from '../core/util';
import { EmptyComponent, PagerComponent } from '../ui/bits';
import { IconComponent } from '../ui/icon';
import { DrawerComponent } from '../ui/overlays';

@Component({
  selector: 'app-logs',
  imports: [FormsModule, IconComponent, EmptyComponent, PagerComponent, DrawerComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <div class="page-head"><div><h1>{{ 'Error logs' | t }}</h1><p>{{ 'Unhandled errors reported by the Identity and Dojo services. Mark them resolved once they\\'re dealt with.' | t }}</p></div>
        <button class="btn" (click)="load()"><ui-icon name="refresh" [size]="16" />{{ 'Refresh' | t }}</button></div>
      <div class="card">
        <div class="toolbar">
          <div class="seg"><button [class.on]="mode() === 'open'" (click)="setMode('open')">{{ 'Open' | t }}</button><button [class.on]="mode() === 'all'" (click)="setMode('all')">{{ 'All' | t }}</button></div>
          <div class="input-wrap grow"><span class="lead"><ui-icon name="search" [size]="17" /></span>
            <input class="input" [placeholder]="'Search message, type or path' | t" [ngModel]="q()" (ngModelChange)="onSearch($event)"></div>
          <select class="select" style="width:auto" [ngModel]="severity()" (ngModelChange)="severity.set($event); page.set(1); load()">
            <option value="">{{ 'Any severity' | t }}</option><option value="Error">{{ 'Error' | t }}</option><option value="Warning">{{ 'Warning' | t }}</option><option value="Info">{{ 'Info' | t }}</option>
          </select>
          @if (q() || severity()) { <button class="btn sm ghost" (click)="clear()"><ui-icon name="x" [size]="14" />{{ 'Clear filters' | t }}</button> }
          <span class="muted">{{ (total() === 1 ? '{n} entry' : '{n} entries') | t:{ n: total() } }}</span>
        </div>
        <div class="table-wrap"><table class="table">
          <thead><tr><th>{{ 'When' | t }}</th><th>{{ 'Severity' | t }}</th><th>{{ 'Error' | t }}</th><th>{{ 'Request' | t }}</th><th>{{ 'Status' | t }}</th><th></th></tr></thead>
          <tbody>
            @if (loading()) { @for (i of [1,2,3,4]; track i) { <tr><td colspan="6"><div class="skeleton" style="height:38px"></div></td></tr> } }
            @for (e of items(); track e.id) {
              <tr class="clickable" (click)="open.set(e); notes = ''">
                <td class="muted nowrap">{{ ago(e.timestamp) }}</td>
                <td><span class="chip" [class.warn]="sev(e) === 'warn'" [class.brand]="sev(e) === 'err'" [class.info]="sev(e) === 'info'">{{ (e.severity || 'Error') | t }}</span></td>
                <td class="msg"><b class="truncate">{{ e.message }}</b><small class="muted mono truncate">{{ e.exceptionType }}</small></td>
                <td class="mono muted nowrap">{{ e.requestMethod }} {{ e.requestPath }}</td>
                <td>@if (e.isResolved) { <span class="chip ok"><ui-icon name="check" [size]="11" [stroke]="3" />{{ 'Resolved' | t }}</span> } @else { <span class="chip warn"><span class="dot"></span>{{ 'Open' | t }}</span> }</td>
                <td class="right"><ui-icon name="chevron-right" [size]="16" /></td>
              </tr>
            }
          </tbody></table></div>
        @if (!loading() && items().length === 0) { <ui-empty icon="shield-check" [title]="'Nothing here' | t" [text]="mode() === 'open' ? ('No open errors. The platform is quiet.' | t) : ('No errors have been logged.' | t)" /> }
        @if (total() > size) { <ui-pager [page]="page()" [pageSize]="size" [total]="total()" (go)="goto($event)" /> }
      </div>
    </div>

    @if (open(); as e) {
      <ui-drawer [title]="'Error details' | t" [subtitle]="e.timestamp.slice(0, 19).replace('T', ' ') + ' UTC'" width="640px" (closed)="open.set(null)">
        <div class="box"><b>{{ e.message }}</b></div>
        <div class="kv">
          <span>{{ 'Type' | t }}</span><code>{{ e.exceptionType || '—' }}</code>
          <span>{{ 'Request' | t }}</span><code>{{ e.requestMethod }} {{ e.requestPath }}</code>
          <span>{{ 'HTTP status' | t }}</span><code>{{ e.statusCode ?? '—' }}</code>
          <span>{{ 'Trace' | t }}</span><code>{{ e.traceId || '—' }}</code>
        </div>
        @if (e.stackTrace) { <div class="field"><label>{{ 'Stack trace' | t }}</label><pre>{{ e.stackTrace }}</pre></div> }
        @if (e.isResolved) { <div class="box ok"><b>{{ 'Resolved' | t }}</b><p>{{ e.resolutionNotes || 'No notes.' }}</p></div> }
        @else { <div class="field"><label>{{ 'Resolution notes' | t }}</label><textarea class="input" [(ngModel)]="notes" [placeholder]="'What was the cause and fix?' | t"></textarea></div> }
        <div footer><button class="btn" (click)="open.set(null)">{{ 'Close' | t }}</button>
          @if (!e.isResolved) { <button class="btn primary" (click)="resolve(e)" [disabled]="busy()"><ui-icon name="check" [size]="16" />{{ 'Mark resolved' | t }}</button> }</div>
      </ui-drawer>
    }`,
  styles: [`
    .toolbar { display: flex; flex-wrap: wrap; align-items: center; gap: 14px; padding: 16px 18px; border-bottom: 1px solid var(--border); }
    .seg { display: inline-flex; padding: 4px; gap: 2px; border-radius: 12px; background: var(--input-bg); border: 1px solid var(--border); }
    .seg button { border: 0; background: transparent; padding: 7px 14px; border-radius: 9px; font-weight: 600; font-size: 12.5px; color: var(--text-2); cursor: pointer; } .seg button.on { background: var(--surface-3); color: var(--text); }
    tr.clickable { cursor: pointer; } .nowrap { white-space: nowrap; } .msg { display: flex; flex-direction: column; max-width: 420px; } .msg small { font-size: 11.5px; }
    td.msg { display: table-cell; } td.msg b, td.msg small { display: block; }
    .box { padding: 16px; border-radius: 14px; background: rgba(229,72,77,.09); border: 1px solid rgba(229,72,77,.28); line-height: 1.5; word-break: break-word; } .box.ok { background: rgba(47,182,124,.09); border-color: rgba(47,182,124,.3); }
    .kv { display: grid; grid-template-columns: 110px 1fr; gap: 10px 14px; align-items: baseline; } .kv span { color: var(--muted); font-size: 12px; font-weight: 600; text-transform: uppercase; letter-spacing: .06em; }
    code { font-family: ui-monospace, Consolas, monospace; font-size: 12.5px; word-break: break-all; }
    pre { margin: 0; padding: 14px; border-radius: 12px; background: var(--bg); border: 1px solid var(--border); font-size: 11.5px; line-height: 1.55; overflow: auto; max-height: 300px; color: var(--text-2); white-space: pre-wrap; word-break: break-word; }`],
})
export class LogsComponent {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  readonly size = 15;
  readonly mode = signal<'open' | 'all'>('open');
  readonly page = signal(1);
  readonly items = signal<ErrorLog[]>([]);
  readonly total = signal(0);
  readonly loading = signal(true);
  readonly open = signal<ErrorLog | null>(null);
  readonly busy = signal(false);
  readonly q = signal('');
  readonly severity = signal('');
  private timer?: ReturnType<typeof setTimeout>;
  notes = '';
  readonly hasItems = computed(() => this.items().length > 0);

  constructor() { void this.load(); }
  ago = timeAgo;
  sev(e: ErrorLog) { const s = (e.severity ?? 'Error').toLowerCase(); return s === 'warning' ? 'warn' : s === 'info' || s === 'information' ? 'info' : 'err'; }
  setMode(m: 'open' | 'all') { this.mode.set(m); this.page.set(1); void this.load(); }
  onSearch(v: string) { this.q.set(v); this.page.set(1); clearTimeout(this.timer); this.timer = setTimeout(() => void this.load(), 350); }
  clear() { this.q.set(''); this.severity.set(''); this.page.set(1); void this.load(); }
  goto(p: number) { this.page.set(p); void this.load(); }

  async load() {
    this.loading.set(true);
    try {
      const r = await this.api.searchErrorLogs({ page: this.page(), pageSize: this.size, sortBy: 'Timestamp', sortDescending: true,
        filters: [
          ...(this.mode() === 'open' ? [{ column: 'IsResolved', operator: 1, value: 'false' }] : []),
          ...(this.severity() ? [{ column: 'Severity', operator: 1, value: this.severity() }] : []),
          ...(this.q().trim() ? [{ column: 'Message', operator: 7, value: this.q().trim() }] : []),
        ] });
      this.items.set(r.items); this.total.set(r.totalCount);
    } catch (e) { this.toast.error(tr('Could not load logs'), errorMessage(e)); }
    finally { this.loading.set(false); }
  }

  async resolve(e: ErrorLog) {
    this.busy.set(true);
    try { await this.api.resolveErrorLog(e.id, this.notes.trim() || 'Resolved from the admin panel');
      this.toast.ok(tr('Marked as resolved')); this.open.set(null); await this.load(); }
    catch (x) { this.toast.error(tr('Could not resolve'), errorMessage(x)); }
    finally { this.busy.set(false); }
  }
}
