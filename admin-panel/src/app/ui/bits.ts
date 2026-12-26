import { TranslatePipe } from '../core/i18n';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { ROLES, roleByName } from '../core/models';
import { hueOf, initials } from '../core/util';
import { IconComponent } from './icon';

@Component({
  selector: 'ui-avatar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="av" [style.width.px]="size()" [style.height.px]="size()" [style.font-size.px]="size() * 0.38"
      [style.background]="bg()">{{ text() }}</span>`,
  styles: [`.av { display: grid; place-items: center; border-radius: 30%; color: #fff; font-weight: 700; font-family: var(--font-display);
    letter-spacing: .02em; box-shadow: 0 0 0 1px rgba(255,255,255,.14) inset, 0 6px 16px -8px rgba(0,0,0,.6); flex: none; }`],
})
export class AvatarComponent {
  readonly name = input.required<string>();
  readonly size = input(40);
  readonly text = computed(() => initials(this.name()));
  readonly bg = computed(() => {
    const h = hueOf(this.name());
    return `linear-gradient(145deg, hsl(${h} 62% 52%), hsl(${(h + 38) % 360} 58% 36%))`;
  });
}

@Component({
  selector: 'ui-role-chip',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (info(); as r) { <span class="chip" [class]="r.tone"><ui-icon [name]="r.icon" [size]="12" [stroke]="2.4" />{{ r.label | t }}</span> }
    @else { <span class="chip">{{ role() }}</span> }`,
})
export class RoleChipComponent {
  readonly role = input.required<string>();
  readonly info = computed(() => roleByName(this.role()) ?? ROLES.find(r => String(r.id) === this.role()));
}

@Component({
  selector: 'ui-empty',
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="empty"><span class="orb"><ui-icon [name]="icon()" [size]="26" /></span><h3>{{ title() }}</h3><p>{{ text() }}</p><ng-content /></div>`,
  styles: [`.empty { display: grid; justify-items: center; text-align: center; gap: 6px; padding: 56px 20px; }
    .orb { width: 64px; height: 64px; border-radius: 22px; display: grid; place-items: center; margin-bottom: 8px; color: var(--brand-400);
      background: radial-gradient(circle at 30% 20%, rgba(192,52,63,.28), rgba(192,52,63,.06)); border: 1px solid rgba(192,52,63,.28); }
    h3 { font-size: 17px; } p { color: var(--muted); max-width: 40ch; margin-bottom: 12px; }`],
})
export class EmptyComponent {
  readonly icon = input('search');
  readonly title = input.required<string>();
  readonly text = input('');
}

@Component({
  selector: 'ui-pager',
  imports: [IconComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="row pg">
      <span class="muted">{{ '{from}–{to} of {total}' | t:{ from: from(), to: to(), total: total() } }}</span>
      <span class="grow"></span>
      <button class="btn sm icon" [disabled]="page() <= 1" (click)="go.emit(page() - 1)" [attr.aria-label]="'Previous' | t"><ui-icon name="chevron-left" [size]="16" /></button>
      <span class="num">{{ page() }} / {{ pages() }}</span>
      <button class="btn sm icon" [disabled]="page() >= pages()" (click)="go.emit(page() + 1)" [attr.aria-label]="'Next' | t"><ui-icon name="chevron-right" [size]="16" /></button>
    </div>`,
  styles: [`.pg { padding: 14px 18px; border-top: 1px solid var(--border); } .num { font-weight: 600; font-size: 12.5px; min-width: 52px; text-align: center; }`],
})
export class PagerComponent {
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly total = input.required<number>();
  readonly go = output<number>();
  readonly pages = computed(() => Math.max(1, Math.ceil(this.total() / this.pageSize())));
  readonly from = computed(() => (this.total() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1));
  readonly to = computed(() => Math.min(this.total(), this.page() * this.pageSize()));
}
