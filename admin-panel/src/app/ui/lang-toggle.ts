import { ChangeDetectionStrategy, Component } from '@angular/core';
import { lang, setLang } from '../core/i18n';
import { IconComponent } from './icon';

/** Switches the interface between English (LTR) and Arabic (RTL). */
@Component({
  selector: 'ui-lang-toggle',
  imports: [IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<button type="button" class="btn sm ghost" (click)="flip()" [attr.aria-label]="lang() === 'ar' ? 'Switch to English' : 'التبديل إلى العربية'">
    <ui-icon name="globe" [size]="16" />{{ lang() === 'ar' ? 'English' : 'العربية' }}</button>`,
})
export class LangToggleComponent {
  readonly lang = lang;
  flip() { setLang(lang() === 'ar' ? 'en' : 'ar'); }
}
