import { TranslatePipe } from '../core/i18n';
import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';
import { Branch, ROLES } from '../core/models';
import { IconComponent } from './icon';

@Component({
  selector: 'ui-role-picker',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="grid">
      @for (r of visible(); track r.id) {
        <button type="button" class="opt" [class.on]="has(r.id)" [class]="r.tone" [disabled]="lockedIds().includes(r.id)" (click)="toggle(r.id)">
          <span class="ico"><ui-icon [name]="r.icon" [size]="18" /></span>
          <span class="txt"><b>{{ r.label | t }}</b><small>{{ r.blurb | t }}</small></span>
          <span class="tick"><ui-icon name="check" [size]="14" [stroke]="3" /></span>
        </button>
      }
    </div>`,
  styles: [`
    .grid { display: grid; gap: 10px; }
    .opt { display: flex; align-items: center; gap: 14px; text-align: start; padding: 12px 14px; border-radius: 14px; cursor: pointer; width: 100%;
      background: var(--input-bg); border: 1px solid var(--border-strong); transition: all .2s var(--ease); color: var(--text); }
    .opt:hover:not(:disabled) { border-color: var(--muted); transform: translateY(-1px); }
    .opt:disabled { opacity: .55; cursor: not-allowed; }
    .ico { width: 38px; height: 38px; border-radius: 12px; display: grid; place-items: center; flex: none; background: var(--surface-3); color: var(--text-2); transition: all .2s; }
    .txt { display: flex; flex-direction: column; min-width: 0; flex: 1; } .txt b { font-size: 13.5px; } .txt small { color: var(--muted); font-size: 12px; line-height: 1.4; }
    .tick { width: 22px; height: 22px; border-radius: 50%; border: 1.5px solid var(--border-strong); display: grid; place-items: center; color: transparent; flex: none; transition: all .2s; }
    .opt.on { border-color: var(--brand); background: linear-gradient(90deg, rgba(192,52,63,.14), rgba(192,52,63,.03)); box-shadow: 0 0 0 3px rgba(192,52,63,.14); }
    .opt.on .ico { background: var(--brand); color: #fff; box-shadow: 0 6px 16px -6px var(--brand-glow); }
    .opt.gold.on { border-color: #e8b23e; background: linear-gradient(90deg, rgba(232,178,62,.16), rgba(232,178,62,.03)); box-shadow: 0 0 0 3px rgba(232,178,62,.16); }
    .opt.gold.on .ico { background: #e8b23e; color: #222; box-shadow: 0 6px 16px -6px rgba(232,178,62,.6); } .opt.gold.on .tick { background: #e8b23e; border-color: #e8b23e; }
    .opt.on .tick { background: var(--brand); border-color: var(--brand); color: #fff; }`],
})
export class RolePickerComponent {
  readonly roles = ROLES;
  readonly value = model<number[]>([]);
  readonly lockedIds = input<number[]>([]);
  /** The Root role is only offered to Root. */
  readonly allowRoot = input(false);
  readonly visible = computed(() => this.roles.filter(r => r.name !== 'Root' || this.allowRoot() || this.value().includes(r.id)));
  has(id: number) { return this.value().includes(id); }
  toggle(id: number) { this.value.update(v => (v.includes(id) ? v.filter(x => x !== id) : [...v, id])); }
}

@Component({
  selector: 'ui-branch-picker',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (branches().length === 0) { <p class="hint">{{ 'No branches yet. Create one from the Branches page.' | t }}</p> }
    @else {
      <div class="row head">
        <span class="hint grow">{{ '{n} of {m} selected' | t:{ n: value().length, m: branches().length } }}</span>
        <button type="button" class="btn sm ghost" (click)="all()">{{ 'All' | t }}</button>
        <button type="button" class="btn sm ghost" (click)="none()">{{ 'None' | t }}</button>
      </div>
      <div class="list">
        @for (b of branches(); track b.id) {
          <button type="button" class="b" [class.on]="has(b.id)" (click)="toggle(b.id)">
            <span class="box"><ui-icon name="check" [size]="13" [stroke]="3.2" /></span>
            <span class="grow"><b>{{ b.name }}</b>
              <small>{{ place(b) }}</small></span>
            @if (!b.enabled) { <span class="chip dim">{{ 'Disabled' | t }}</span> }
          </button>
        }
      </div>
    }`,
  styles: [`
    .head { margin-bottom: 8px; } .list { display: grid; gap: 8px; max-height: 280px; overflow: auto; padding: 2px; }
    .b { display: flex; align-items: center; gap: 12px; padding: 10px 12px; border-radius: 12px; background: var(--input-bg); border: 1px solid var(--border-strong); cursor: pointer; text-align: start; color: var(--text); transition: all .2s; }
    .b:hover { border-color: var(--muted); } .b b { font-size: 13.5px; display: block; } .b small { color: var(--muted); font-size: 12px; }
    .box { width: 20px; height: 20px; border-radius: 6px; border: 1.5px solid var(--border-strong); display: grid; place-items: center; color: transparent; flex: none; transition: all .2s; }
    .b.on { border-color: var(--brand); background: rgba(192,52,63,.08); } .b.on .box { background: var(--brand); border-color: var(--brand); color: #fff; }`],
})
export class BranchPickerComponent {
  readonly branches = input.required<Branch[]>();
  readonly value = model<string[]>([]);
  readonly count = computed(() => this.value().length);
  place(b: Branch) { return [b.addressCity, b.addressCountry].filter(Boolean).join(', ') || b.email; }
  has(id: string) { return this.value().includes(id); }
  toggle(id: string) { this.value.update(v => (v.includes(id) ? v.filter(x => x !== id) : [...v, id])); }
  all() { this.value.set(this.branches().map(b => b.id)); }
  none() { this.value.set([]); }
}
