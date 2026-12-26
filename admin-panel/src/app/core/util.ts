import { HttpErrorResponse } from '@angular/common/http';
import { lang, tr } from './i18n';

/** The most useful sentence we can pull out of an API error. */
export function errorMessage(e: unknown): string {
  if (e instanceof HttpErrorResponse) {
    if (e.status === 0) return tr('Cannot reach the Identity API. Check the connection settings.');
    const b = e.error;
    if (typeof b === 'string' && b) return b;
    if (b?.error) return tr(String(b.error));
    if (b?.errors && typeof b.errors === 'object') {
      const first = Object.values(b.errors).flat()[0];
      if (first) return String(first);
    }
    if (b?.detail) return String(b.detail);
    if (b?.title) return String(b.title);
    if (e.status === 429) return tr('Too many attempts. Wait a minute and try again.');
    if (e.status === 423) return tr('This account is temporarily locked.');
    if (e.status === 403) return tr('You do not have permission to do that.');
    return tr('Request failed ({s}).', { s: e.status });
  }
  return e instanceof Error ? e.message : tr('Something went wrong.');
}

export function initials(name: string): string {
  const parts = (name || '?').split(/[\s@._-]+/).filter(Boolean);
  return ((parts[0]?.[0] ?? '?') + (parts[1]?.[0] ?? '')).toUpperCase();
}

/** Stable pleasant hue from a string, for avatars. */
export function hueOf(s: string): number {
  let h = 0;
  for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) >>> 0;
  return h % 360;
}

export function timeAgo(iso?: string | null): string {
  if (!iso) return tr('never');
  const diff = Date.now() - new Date(iso).getTime();
  const m = Math.round(diff / 60000);
  if (m < 1) return tr('just now');
  if (m < 60) return tr('{n}m ago', { n: m });
  const h = Math.round(m / 60);
  if (h < 24) return tr('{n}h ago', { n: h });
  const d = Math.round(h / 24);
  if (d < 30) return tr('{n}d ago', { n: d });
  return new Date(iso).toLocaleDateString(lang() === 'ar' ? 'ar-JO-u-nu-latn' : undefined, { year: 'numeric', month: 'short', day: 'numeric' });
}

/** A lowercase letters/numbers/hyphens subdomain from a center name. */
export function slugify(name: string): string {
  const s = name.toLowerCase().normalize('NFKD').replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 44);
  return s.length >= 3 ? s : `center-${Math.random().toString(36).slice(2, 7)}`;
}
