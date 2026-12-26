import { TranslatePipe } from '../core/i18n';
import { ChangeDetectionStrategy, Component, ElementRef, HostListener, computed, inject, input, model, signal } from '@angular/core';
import { IconComponent } from './icon';

export interface SelectOption { id: string; label: string; hint?: string; /** ISO country code → shows a flag. */ flag?: string; /** Extra words the search matches (e.g. the English name). */ keywords?: string; /** Shown in the closed box instead of the label. */ short?: string; }

/** A drop-down you can type into to filter, with keyboard support. */
@Component({
  selector: 'ui-search-select',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button type="button" class="select trigger" [class.open]="open()" (click)="toggle()" (keydown)="onTriggerKey($event)">
      @if (current()?.flag) { <img class="flag" [src]="'flags/' + current()!.flag + '.svg'" alt="" width="20" height="15"> }
      <span class="v truncate" [class.ph]="!current()">{{ current()?.short ?? current()?.label ?? placeholder() }}</span>
    </button>
    @if (open()) {
      <div class="panel" [style.top.px]="pos().top" [style.left.px]="pos().left" [style.width.px]="pos().width" [style.max-height.px]="pos().max">
        <div class="find"><ui-icon name="search" [size]="15" />
          <input #q class="q" type="text" [placeholder]="searchPlaceholder()" [value]="query()" (input)="onQuery($any($event.target).value)" (keydown)="onKey($event)" autocomplete="off"></div>
        <div class="list" role="listbox">
          @for (o of shown(); track o.id; let i = $index) {
            <button type="button" class="opt" role="option" [class.on]="o.id === value()" [class.hl]="i === active()" (mouseenter)="active.set(i)" (click)="pick(o)">
              @if (o.flag) { <img class="flag" [src]="'flags/' + o.flag + '.svg'" alt="" width="20" height="15"> }
              <span class="truncate">{{ o.label }}</span>
              @if (o.hint) { <small class="muted">{{ o.hint }}</small> }
              @if (o.id === value()) { <ui-icon name="check" [size]="14" [stroke]="3" /> }
            </button>
          } @empty { <p class="none">{{ 'No match for “{q}”' | t:{ q: query() } }}</p> }
        </div>
      </div>
    }`,
  styles: [`
    :host { display: block; position: relative; min-width: 0; }
    .trigger { width: 100%; text-align: start; display: flex; align-items: center; gap: 8px; } .flag { flex: none; width: 20px; height: 15px; border-radius: 3px; object-fit: cover; box-shadow: 0 0 0 1px rgba(255,255,255,.14); } .v { flex: 1; min-width: 0; } .ph { color: var(--muted); }
    .panel { position: fixed; z-index: 400; display: flex; flex-direction: column; background: var(--surface-2); border: 1px solid var(--border-strong); border-radius: 14px;
      box-shadow: 0 24px 50px -16px rgba(0,0,0,.6); overflow: hidden; animation: pop .16s var(--ease) both; }
    @keyframes pop { from { opacity: 0; transform: translateY(-4px) scale(.98); } }
    .find { display: flex; align-items: center; gap: 8px; padding: 10px 12px; border-bottom: 1px solid var(--border); color: var(--muted); }
    .q { flex: 1; min-width: 0; background: transparent; border: 0; outline: 0; color: var(--text); font: inherit; font-size: 14px; }
    .list { overflow-y: auto; padding: 6px; display: flex; flex-direction: column; gap: 2px; }
    .opt { display: flex; align-items: center; gap: 10px; padding: 9px 10px; border-radius: 10px; border: 0; background: transparent; color: var(--text); font: inherit; font-size: 14px; text-align: start; cursor: pointer; }
    .opt > span { flex: 1; min-width: 0; } .opt.hl { background: var(--surface-3); } .opt.on { color: var(--brand-400); font-weight: 600; }
    .none { padding: 14px; text-align: center; color: var(--muted); font-size: 13px; margin: 0; }`],
})
export class SearchSelectComponent {
  private readonly el = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly options = input.required<SelectOption[]>();
  readonly value = model<string>('');
  readonly placeholder = input('Select…');
  readonly searchPlaceholder = input('Search…');
  /** When set, adds a first option with an empty value (e.g. “All centers”). */
  readonly emptyLabel = input<string | null>(null);

  readonly open = signal(false);
  readonly query = signal('');
  readonly active = signal(0);
  readonly pos = signal({ top: 0, left: 0, width: 0, max: 320 });

  private readonly all = computed<SelectOption[]>(() => {
    const e = this.emptyLabel();
    return e === null ? this.options() : [{ id: '', label: e }, ...this.options()];
  });
  readonly shown = computed(() => {
    const q = this.query().trim().toLowerCase();
    return q ? this.all().filter(o => o.label.toLowerCase().includes(q) || (o.hint ?? '').toLowerCase().includes(q) || (o.keywords ?? '').toLowerCase().includes(q)) : this.all();
  });
  readonly current = computed(() => {
    const v = this.value();
    return this.all().find(o => o.id === v) ?? null;
  });

  toggle() { this.open() ? this.close() : this.show(); }

  private show() {
    const r = this.el.nativeElement.getBoundingClientRect();
    const below = window.innerHeight - r.bottom - 12, above = r.top - 12;
    const up = below < 220 && above > below;
    const max = Math.max(160, Math.min(340, up ? above : below));
    this.pos.set({ top: up ? Math.max(8, r.top - max - 6) : r.bottom + 6, left: r.left, width: Math.max(r.width, 270), max });
    this.query.set('');
    this.active.set(Math.max(0, this.shown().findIndex(o => o.id === this.value())));
    this.open.set(true);
    const want = this.pos();
    setTimeout(() => {
      const host = this.el.nativeElement;
      // Inside a transformed ancestor (an animating drawer) "fixed" is relative to it, so measure and correct.
      const p = host.querySelector<HTMLElement>('.panel')?.getBoundingClientRect();
      if (p && (Math.abs(p.left - want.left) > 1 || Math.abs(p.top - want.top) > 1))
        this.pos.update(v => ({ ...v, left: v.left + (want.left - p.left), top: v.top + (want.top - p.top) }));
      host.querySelector<HTMLInputElement>('.q')?.focus();
    });
  }

  close() { this.open.set(false); }
  pick(o: SelectOption) { this.value.set(o.id); this.close(); this.el.nativeElement.querySelector<HTMLElement>('.trigger')?.focus(); }
  onQuery(v: string) { this.query.set(v); this.active.set(0); }

  onTriggerKey(e: KeyboardEvent) {
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); if (!this.open()) this.show(); }
  }

  onKey(e: KeyboardEvent) {
    const n = this.shown().length;
    if (e.key === 'ArrowDown') { e.preventDefault(); this.active.update(i => Math.min(n - 1, i + 1)); this.scrollActive(); }
    else if (e.key === 'ArrowUp') { e.preventDefault(); this.active.update(i => Math.max(0, i - 1)); this.scrollActive(); }
    else if (e.key === 'Enter') { e.preventDefault(); const o = this.shown()[this.active()]; if (o) this.pick(o); }
    else if (e.key === 'Escape') { e.preventDefault(); e.stopPropagation(); this.close(); }
    else if (e.key === 'Tab') this.close();
  }

  private scrollActive() { setTimeout(() => this.el.nativeElement.querySelector('.opt.hl')?.scrollIntoView({ block: 'nearest' })); }

  @HostListener('document:mousedown', ['$event'])
  onDoc(e: MouseEvent) { if (this.open() && !this.el.nativeElement.contains(e.target as Node)) this.close(); }
  @HostListener('window:resize') onResize() { this.close(); }
  @HostListener('window:scroll', ['$event'])
  onScroll(e: Event) { if (this.open() && !this.el.nativeElement.contains(e.target as Node)) this.close(); }
}
