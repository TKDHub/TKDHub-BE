import { HttpErrorResponse } from '@angular/common/http';

/** The most useful sentence we can pull out of an API error. */
export function errorMessage(e: unknown): string {
  if (e instanceof HttpErrorResponse) {
    if (e.status === 0) return 'Cannot reach the Identity API. Check the connection settings.';
    const b = e.error;
    if (typeof b === 'string' && b) return b;
    if (b?.error) return String(b.error);
    if (b?.errors && typeof b.errors === 'object') {
      const first = Object.values(b.errors).flat()[0];
      if (first) return String(first);
    }
    if (b?.detail) return String(b.detail);
    if (b?.title) return String(b.title);
    if (e.status === 429) return 'Too many attempts. Wait a minute and try again.';
    if (e.status === 423) return 'This account is temporarily locked.';
    if (e.status === 403) return 'You do not have permission to do that.';
    return `Request failed (${e.status}).`;
  }
  return e instanceof Error ? e.message : 'Something went wrong.';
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
  if (!iso) return 'never';
  const diff = Date.now() - new Date(iso).getTime();
  const m = Math.round(diff / 60000);
  if (m < 1) return 'just now';
  if (m < 60) return `${m}m ago`;
  const h = Math.round(m / 60);
  if (h < 24) return `${h}h ago`;
  const d = Math.round(h / 24);
  if (d < 30) return `${d}d ago`;
  return new Date(iso).toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' });
}
