import { Injectable, signal } from '@angular/core';

export interface Toast { id: number; kind: 'ok' | 'error' | 'info'; title: string; text?: string; }

@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly toasts = signal<Toast[]>([]);
  private seq = 0;

  show(kind: Toast['kind'], title: string, text?: string, ms = 4200): void {
    const id = ++this.seq;
    this.toasts.update(t => [...t, { id, kind, title, text }]);
    setTimeout(() => this.dismiss(id), ms);
  }

  ok(title: string, text?: string) { this.show('ok', title, text); }
  error(title: string, text?: string) { this.show('error', title, text, 6500); }
  info(title: string, text?: string) { this.show('info', title, text); }
  dismiss(id: number) { this.toasts.update(t => t.filter(x => x.id !== id)); }
}
