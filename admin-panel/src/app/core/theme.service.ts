import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly theme = signal<'dark' | 'light'>((document.documentElement.getAttribute('data-theme') as 'dark' | 'light') ?? 'dark');

  toggle(): void { this.set(this.theme() === 'dark' ? 'light' : 'dark'); }

  set(theme: 'dark' | 'light'): void {
    this.theme.set(theme);
    document.documentElement.setAttribute('data-theme', theme);
    try { localStorage.setItem('tkdhub.admin.theme', theme); } catch { /* ignore */ }
  }
}
