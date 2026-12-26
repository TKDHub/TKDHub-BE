import { TranslatePipe } from '../core/i18n';
import { ChangeDetectionStrategy, Component, HostListener, inject, input, output } from '@angular/core';
import { ConfirmService } from '../core/confirm.service';
import { ToastService } from '../core/toast.service';
import { IconComponent } from './icon';

@Component({
  selector: 'ui-toasts',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="stack" aria-live="polite">
      @for (t of toast.toasts(); track t.id) {
        <div class="toast glass" [class]="t.kind" (click)="toast.dismiss(t.id)">
          <span class="ic"><ui-icon [name]="t.kind === 'ok' ? 'check' : t.kind === 'error' ? 'alert' : 'info'" [size]="16" [stroke]="2.6" /></span>
          <div class="grow">
            <b>{{ t.title | t }}</b>
            @if (t.text) { <p>{{ t.text | t }}</p> }
          </div>
        </div>
      }
    </div>`,
  styles: [`
    .stack { position: fixed; inset-inline-end: 22px; bottom: 22px; z-index: 1000; display: flex; flex-direction: column; gap: 10px; width: min(380px, calc(100vw - 32px)); }
    .toast { display: flex; gap: 12px; padding: 14px 16px; border-radius: 14px; box-shadow: var(--shadow-pop); cursor: pointer; animation: slide .35s var(--ease) both; }
    .toast b { font-size: 13.5px; } .toast p { font-size: 12.5px; color: var(--text-2); margin-top: 2px; }
    .ic { width: 28px; height: 28px; border-radius: 9px; display: grid; place-items: center; flex: none; color: #fff; }
    .ok .ic { background: var(--ok); } .error .ic { background: #e5484d; } .info .ic { background: var(--info); }
    .error { border-color: rgba(229,72,77,.4); }
    @keyframes slide { from { opacity: 0; transform: translateX(calc(30px * var(--dx))) scale(.96); } to { opacity: 1; transform: none; } }`],
})
export class ToastsComponent { readonly toast = inject(ToastService); }

@Component({
  selector: 'ui-confirm',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (svc.current(); as c) {
      <div class="scrim" (click)="svc.answer(false)">
        <div class="dlg card" (click)="$event.stopPropagation()" role="alertdialog" aria-modal="true">
          <div class="badge" [class.danger]="c.danger"><ui-icon [name]="c.danger ? 'trash' : 'info'" [size]="22" /></div>
          <h3>{{ c.title | t }}</h3>
          <p>{{ c.text | t }}</p>
          <div class="row actions">
            <button class="btn grow" (click)="svc.answer(false)">{{ 'Cancel' | t }}</button>
            <button class="btn grow" [class.primary]="!c.danger" [class.danger]="c.danger" (click)="svc.answer(true)" autofocus>{{ (c.confirmLabel ?? 'Confirm') | t }}</button>
          </div>
        </div>
      </div>
    }`,
  styles: [`
    .scrim { position: fixed; inset: 0; z-index: 900; background: rgba(5,6,8,.62); backdrop-filter: blur(6px); display: grid; place-items: center; padding: 20px; animation: fade .2s both; }
    .dlg { width: min(420px, 100%); padding: 28px; text-align: center; box-shadow: var(--shadow-pop); animation: pop .3s var(--ease) both; }
    .badge { width: 52px; height: 52px; border-radius: 16px; margin: 0 auto 16px; display: grid; place-items: center; background: rgba(77,141,247,.14); color: var(--info); }
    .badge.danger { background: rgba(229,72,77,.14); color: #ff6b75; }
    h3 { font-size: 19px; } p { color: var(--text-2); margin: 8px 0 24px; }
    @keyframes pop { from { opacity: 0; transform: translateY(12px) scale(.95); } to { opacity: 1; transform: none; } }`],
})
export class ConfirmComponent {
  readonly svc = inject(ConfirmService);
  @HostListener('document:keydown.escape') esc() { if (this.svc.current()) this.svc.answer(false); }
}

/** Right-hand slide-over panel. Content goes in the default slot, footer actions in [footer]. */
@Component({
  selector: 'ui-drawer',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="scrim" (click)="closed.emit()">
      <aside class="panel" (click)="$event.stopPropagation()" role="dialog" aria-modal="true" [style.width]="width()">
        <header>
          <div class="grow"><h2>{{ title() | t }}</h2>@if (subtitle()) { <p>{{ subtitle() | t }}</p> }</div>
          <button class="btn icon ghost" (click)="closed.emit()" aria-label="Close"><ui-icon name="x" /></button>
        </header>
        <div class="body"><ng-content /></div>
        <footer><ng-content select="[footer]" /></footer>
      </aside>
    </div>`,
  styles: [`
    .scrim { position: fixed; inset: 0; z-index: 800; background: rgba(5,6,8,.55); backdrop-filter: blur(4px); display: flex; justify-content: flex-end; animation: fade .2s both; }
    .panel { height: 100%; max-width: 100vw; background: var(--surface); border-inline-start: 1px solid var(--border-strong); box-shadow: var(--shadow-pop); display: flex; flex-direction: column; animation: in .35s var(--ease) both; }
    header { display: flex; align-items: flex-start; gap: 12px; padding: 24px 26px 18px; border-bottom: 1px solid var(--border); }
    header h2 { font-size: 21px; } header p { color: var(--muted); margin-top: 4px; font-size: 13px; }
    .body { flex: 1; overflow: auto; padding: 24px 26px; display: flex; flex-direction: column; gap: 22px; }
    .body > * { flex-shrink: 0; }
    footer { padding: 16px 26px; border-top: 1px solid var(--border); display: flex; gap: 10px; justify-content: flex-end; background: var(--surface-2); }
    footer:empty { display: none; }
    @keyframes in { from { transform: translateX(calc(60px * var(--dx))); opacity: 0; } to { transform: none; opacity: 1; } }`],
})
export class DrawerComponent {
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
  readonly width = input('520px');
  readonly closed = output<void>();
  @HostListener('document:keydown.escape') esc() { this.closed.emit(); }
}
