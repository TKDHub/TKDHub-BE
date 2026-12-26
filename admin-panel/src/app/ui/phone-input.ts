import { TranslatePipe, lang } from '../core/i18n';
import { ChangeDetectionStrategy, Component, computed, effect, input, model, signal, untracked } from '@angular/core';
import { COUNTRIES, DEFAULT_ISO, joinPhone, splitPhone } from '../core/countries';
import { SearchSelectComponent, SelectOption } from './search-select';

/** A phone field with a searchable country-code picker. The value is stored like +962791234567. */
@Component({
  selector: 'ui-phone-input',
  imports: [SearchSelectComponent, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="wrap">
      <ui-search-select class="cc" [options]="options()" [value]="iso()" (valueChange)="onIso($event)" [searchPlaceholder]="'Search country or code…' | t" />
      <input class="input" type="tel" inputmode="tel" autocomplete="off" [placeholder]="placeholder()" [value]="national()" (input)="onNational($any($event.target).value)">
    </div>`,
  styles: [`
    .wrap { display: flex; gap: 8px; } .cc { flex: none; width: 132px; } input { flex: 1; min-width: 0; direction: ltr; text-align: start; }
    :host-context([dir=rtl]) input { text-align: right; } :host-context([dir=rtl]) .wrap { direction: ltr; }`],
})
export class PhoneInputComponent {
  readonly value = model<string>('');
  readonly placeholder = input('79 123 4567');
  readonly iso = signal(DEFAULT_ISO);
  readonly national = signal('');
  /** Country names follow the interface language (and stay searchable by their English name too). */
  readonly options = computed<SelectOption[]>(() => {
    const names = lang() === 'ar' ? new Intl.DisplayNames(['ar'], { type: 'region' }) : null;
    return COUNTRIES.map(c => {
      const local = names?.of(c.iso);
      return { id: c.iso, label: local && local !== c.iso ? local : c.name, hint: c.dial, short: c.dial, flag: c.iso.toLowerCase(), keywords: c.name };
    });
  });

  constructor() {
    // Follow outside changes (e.g. opening another person) without disturbing what's being typed.
    effect(() => {
      const v = this.value();
      untracked(() => {
        if (v === joinPhone(this.iso(), this.national())) return;
        const p = splitPhone(v, this.iso());
        this.iso.set(p.iso); this.national.set(p.national);
      });
    });
  }

  onIso(iso: string) { this.iso.set(iso); this.value.set(joinPhone(iso, this.national())); }
  onNational(raw: string) {
    const digits = raw.replace(/[^\d]/g, '');
    this.national.set(digits);
    this.value.set(joinPhone(this.iso(), digits));
  }
}
