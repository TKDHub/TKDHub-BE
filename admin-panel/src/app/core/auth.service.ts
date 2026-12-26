import { tr } from './i18n';
import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ConnectionService } from './connection.service';
import { Session } from './models';

const KEY = 'tkdhub.admin.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly conn = inject(ConnectionService);
  private readonly router = inject(Router);

  readonly session = signal<Session | null>(this.load());
  readonly isAuthenticated = computed(() => this.session() !== null);
  /** Root sits above the owners of every center. */
  readonly isRoot = computed(() => this.session()?.roles.includes('Root') ?? false);
  /** An owner of their own center, or Root — the only people who may use this console. */
  readonly isOwner = computed(() => (this.session()?.roles.includes('SuberAdmin') ?? false) || this.isRoot());

  private refreshing: Promise<boolean> | null = null;

  private load(): Session | null {
    try {
      const raw = localStorage.getItem(KEY);
      return raw ? (JSON.parse(raw) as Session) : null;
    } catch { return null; }
  }

  private store(s: Session | null): void {
    this.session.set(s);
    if (s) localStorage.setItem(KEY, JSON.stringify(s)); else localStorage.removeItem(KEY);
  }

  async login(username: string, password: string): Promise<Session> {
    const dto = await firstValueFrom(this.http.post<Session>(`${this.conn.url}/api/Authentication/login`, { username, password }));
    if (!dto.roles?.includes('SuberAdmin') && !dto.roles?.includes('Root')) {
      throw new Error(tr('Only a center owner can use the admin panel.'));
    }
    this.store(dto);
    return dto;
  }

  /** Swaps the refresh token for a new pair. Concurrent callers share one request. */
  refresh(): Promise<boolean> {
    const current = this.session();
    if (!current?.refreshToken) return Promise.resolve(false);
    this.refreshing ??= firstValueFrom(
      this.http.post<Session>(`${this.conn.url}/api/Authentication/refresh-token`, { refreshToken: current.refreshToken }))
      .then(next => { this.store({ ...current, ...next, roles: next.roles ?? current.roles, tenant: next.tenant ?? current.tenant }); return true; })
      .catch(() => false)
      .finally(() => { this.refreshing = null; });
    return this.refreshing;
  }

  async logout(callApi = true): Promise<void> {
    if (callApi && this.session()) {
      try { await firstValueFrom(this.http.post(`${this.conn.url}/api/User/logout`, {})); } catch { /* token may already be dead */ }
    }
    this.store(null);
    await this.router.navigate(['/login']);
  }
}

