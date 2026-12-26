import { Pipe, PipeTransform, signal } from '@angular/core';
import { AR } from './ar';

export type Lang = 'en' | 'ar';
const KEY = 'tkdhub.admin.lang';

function initial(): Lang {
  try { const s = localStorage.getItem(KEY); if (s === 'ar' || s === 'en') return s; } catch { /* storage blocked */ }
  return (typeof navigator !== 'undefined' && (navigator.language || '').toLowerCase().startsWith('ar')) ? 'ar' : 'en';
}

/** The interface language. Reading it inside a template or computed makes that part react to changes. */
export const lang = signal<Lang>(initial());

function apply(l: Lang) {
  if (typeof document === 'undefined') return;
  document.documentElement.lang = l;
  document.documentElement.dir = l === 'ar' ? 'rtl' : 'ltr';
}
apply(lang());

export function setLang(l: Lang) {
  lang.set(l);
  apply(l);
  try { localStorage.setItem(KEY, l); } catch { /* storage blocked */ }
}

/** Translates an English phrase. `{name}` placeholders are filled from `params`. Unknown phrases stay in English. */
export function tr(key: string, params?: Record<string, string | number>): string {
  let s = lang() === 'ar' ? (AR[key] ?? key) : key;
  if (params) s = s.replace(/\{(\w+)\}/g, (_, k: string) => String(params[k] ?? ''));
  return s;
}

/** `{{ 'Add user' | t }}` — impure on purpose so it follows the language signal. */
@Pipe({ name: 't', pure: false })
export class TranslatePipe implements PipeTransform {
  transform(key: string | null | undefined, params?: Record<string, string | number>): string {
    return key ? tr(key, params) : '';
  }
}
