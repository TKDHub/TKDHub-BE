import { HttpClient, HttpErrorResponse } from '@angular/common/http';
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
  readonly isOwner = computed(() => this.session()?.roles.includes('SuberAdmin') ?? false);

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
    if (!dto.roles?.includes('SuberAdmin')) {
      throw new Error('Only the center owner can use the admin panel.');
    }
    this.store(dto);
    return dto;
  }

  /**
   * Creates a new center: its tenant, the owner account, then (optionally) a first branch, and signs the owner in.
   * If the owner can't be created the half-made tenant is removed again.
   */
  async signUp(input: { centerName: string; username: string; email: string; phone: string; password: string; firstBranch: string }): Promise<Session> {
    const base = slugify(input.centerName);
    let tenant: { id: string } | null = null;
    for (let attempt = 0; attempt < 3 && !tenant; attempt++) {
      const subdomain = attempt === 0 ? base : `${base.slice(0, 44)}-${Math.random().toString(36).slice(2, 6)}`;
      try {
        tenant = await firstValueFrom(this.http.post<{ id: string }>(`${this.conn.url}/api/Tenants`,
          { name: input.centerName, subdomain, contactEmail: input.email }));
      } catch (e) {
        const taken = e instanceof HttpErrorResponse && /subdomain|exist|already/i.test(JSON.stringify(e.error ?? ''));
        if (!taken || attempt === 2) throw e;
      }
    }
    try {
      await firstValueFrom(this.http.post(`${this.conn.url}/api/Authentication/register`, {
        tenantId: tenant!.id, username: input.username, email: input.email, phoneNumber: input.phone,
        password: input.password, confirmPassword: input.password, roles: [1], branchIds: [],
      }));
    } catch (e) {
      try { await firstValueFrom(this.http.delete(`${this.conn.url}/api/Tenants/${tenant!.id}`)); } catch { /* best effort */ }
      throw e;
    }
    const session = await this.login(input.username, input.password);
    if (input.firstBranch.trim()) {
      try {
        await firstValueFrom(this.http.post(`${this.conn.url}/api/Branches`, {
          tenantId: tenant!.id, name: input.firstBranch.trim(), email: input.email, phoneNumber: input.phone || undefined, enabled: true,
        }));
      } catch { /* the owner can add a branch from the Branches page */ }
    }
    return session;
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

function slugify(name: string): string {
  const s = name.toLowerCase().normalize('NFKD').replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 44);
  return s.length >= 3 ? s : `center-${Math.random().toString(36).slice(2, 7)}`;
}
