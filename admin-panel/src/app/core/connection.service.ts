import { Injectable, signal } from '@angular/core';

const KEY = 'tkdhub.admin.connection';

export interface Connection {
  identityUrl: string;
  restKey: string;
}

/** Where the Identity API lives and the shared key it expects. Kept in the browser, never in the repo. */
@Injectable({ providedIn: 'root' })
export class ConnectionService {
  /** On a deployed host named admin.<domain> the API is assumed to be identity.<domain>. */
  private readonly defaults: Connection = {
    identityUrl: location.hostname.startsWith('admin.')
      ? `${location.protocol}//identity.${location.hostname.slice('admin.'.length)}`
      : 'http://localhost:5106',
    restKey: '',
  };
  readonly value = signal<Connection>(this.load());

  private load(): Connection {
    try {
      const raw = localStorage.getItem(KEY);
      if (raw) return { ...this.defaults, ...JSON.parse(raw) };
    } catch { /* ignore */ }
    return { ...this.defaults };
  }

  save(next: Connection): void {
    const clean = { identityUrl: next.identityUrl.trim().replace(/\/+$/, ''), restKey: next.restKey.trim() };
    this.value.set(clean);
    localStorage.setItem(KEY, JSON.stringify(clean));
  }

  get url(): string { return this.value().identityUrl; }
  get restKey(): string { return this.value().restKey; }
}
