import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AuthService } from './auth.service';
import { ConnectionService } from './connection.service';
import { Branch, ErrorLog, Paged, PagedRequest, Tenant, UserProfile } from './models';
import { slugify } from './util';

export interface NewUser {
  /** The center the user joins. Root picks it; an owner's own center is used when left out. */
  tenantId?: string;
  username: string; email: string; phoneNumber: string; password: string; roles: number[]; branchIds: string[];
}

export interface BranchInput {
  name: string; email: string; phoneNumber?: string; enabled: boolean;
  addressCountry?: string; addressState?: string; addressCity?: string; addressStreet?: string;
  timeZone?: string; currency?: string;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly conn = inject(ConnectionService);
  private readonly auth = inject(AuthService);

  private u(path: string): string { return `${this.conn.url}${path}`; }
  private get tenantId(): string { return this.auth.session()!.tenant.id; }

  /** Root acts inside one center by naming it; for everyone else the header is ignored by the API. */
  private acting(tenantId?: string) {
    return this.auth.isRoot() && tenantId ? { headers: { 'X-Tenant-Id': tenantId } } : {};
  }

  // ── Users ────────────────────────────────────────────────────────────────
  searchUsers(req: PagedRequest): Promise<Paged<UserProfile>> {
    return firstValueFrom(this.http.post<Paged<UserProfile>>(this.u('/api/User/search'), req));
  }

  getUser(id: string): Promise<UserProfile> {
    return firstValueFrom(this.http.get<UserProfile>(this.u(`/api/User/${id}`)));
  }

  createUser(u: NewUser): Promise<unknown> {
    return firstValueFrom(this.http.post(this.u('/api/Authentication/register'), {
      tenantId: u.tenantId ?? this.tenantId, username: u.username, email: u.email, phoneNumber: u.phoneNumber,
      password: u.password, confirmPassword: u.password, roles: u.roles, branchIds: u.branchIds,
    }, this.acting(u.tenantId)));
  }

  /** Any field left out stays as it is; `roles` replaces the full set; `branchIds` replaces the branches. */
  updateUser(id: string, patch: { email?: string; phoneNumber?: string; active?: boolean; roles?: number[]; branchIds?: string[] }): Promise<UserProfile> {
    return firstValueFrom(this.http.put<UserProfile>(this.u(`/api/User/${id}`), patch));
  }

  deleteUser(id: string): Promise<unknown> {
    return firstValueFrom(this.http.delete(this.u(`/api/User/${id}`)));
  }

  changePassword(oldPassword: string, newPassword: string): Promise<unknown> {
    return firstValueFrom(this.http.post(this.u('/api/User/change-password'), {
      userId: this.auth.session()!.userId, oldPassword, newPassword, confirmPassword: newPassword,
    }));
  }

  // ── Branches ─────────────────────────────────────────────────────────────
  searchBranches(req: PagedRequest): Promise<Paged<Branch>> {
    return firstValueFrom(this.http.post<Paged<Branch>>(this.u('/api/Branches/search'), req));
  }

  createBranch(b: BranchInput, tenantId?: string): Promise<Branch> {
    const t = tenantId ?? this.tenantId;
    return firstValueFrom(this.http.post<Branch>(this.u('/api/Branches'), { ...b, tenantId: t }, this.acting(t)));
  }

  updateBranch(id: string, b: BranchInput, tenantId?: string): Promise<Branch> {
    const t = tenantId ?? this.tenantId;
    return firstValueFrom(this.http.put<Branch>(this.u(`/api/Branches/${id}`), { ...b, branchId: id, tenantId: t }, this.acting(t)));
  }

  deleteBranch(id: string): Promise<unknown> {
    return firstValueFrom(this.http.delete(this.u(`/api/Branches/${id}`)));
  }

  // ── Tenants ──────────────────────────────────────────────────────────────
  searchTenants(req: PagedRequest): Promise<Paged<Tenant>> {
    return firstValueFrom(this.http.post<Paged<Tenant>>(this.u('/api/Tenants/search'), req));
  }

  /** Root only: a new center — its tenant, its owner account and (optionally) a first branch. */
  async createCenter(c: { name: string; contactEmail: string; owner: { username: string; phoneNumber: string; password: string }; firstBranch: string }): Promise<Tenant> {
    const base = slugify(c.name);
    let tenant: Tenant | null = null;
    for (let attempt = 0; attempt < 3 && !tenant; attempt++) {
      const subdomain = attempt === 0 ? base : `${base.slice(0, 44)}-${Math.random().toString(36).slice(2, 6)}`;
      try { tenant = await this.createTenant({ name: c.name, subdomain, contactEmail: c.contactEmail }); }
      catch (e) {
        const taken = e instanceof HttpErrorResponse && /subdomain|exist|already/i.test(JSON.stringify(e.error ?? ''));
        if (!taken || attempt === 2) throw e;
      }
    }
    try {
      await this.createUser({ tenantId: tenant!.id, username: c.owner.username, email: c.contactEmail, phoneNumber: c.owner.phoneNumber, password: c.owner.password, roles: [1], branchIds: [] });
    } catch (e) {
      try { await firstValueFrom(this.http.delete(this.u(`/api/Tenants/${tenant!.id}`))); } catch { /* best effort */ }
      throw e;
    }
    if (c.firstBranch.trim()) {
      try { await this.createBranch({ name: c.firstBranch.trim(), email: c.contactEmail, enabled: true }, tenant!.id); } catch { /* can be added later */ }
    }
    return tenant!;
  }

  createTenant(t: { name: string; subdomain: string; contactEmail: string }): Promise<Tenant> {
    return firstValueFrom(this.http.post<Tenant>(this.u('/api/Tenants'), t));
  }

  updateTenant(id: string, t: { name: string; subdomain: string; contactEmail: string }): Promise<unknown> {
    return firstValueFrom(this.http.put(this.u('/api/Tenants'), { ...t, tenantId: id }));
  }

  // ── Error logs ───────────────────────────────────────────────────────────
  searchErrorLogs(req: PagedRequest): Promise<Paged<ErrorLog>> {
    return firstValueFrom(this.http.post<Paged<ErrorLog>>(this.u('/api/ErrorLogs/search'), req));
  }

  resolveErrorLog(id: string, notes: string): Promise<unknown> {
    return firstValueFrom(this.http.post(this.u('/api/ErrorLogs/resolve'), { id, notes }));
  }

  health(): Promise<unknown> {
    return firstValueFrom(this.http.get(this.u('/health'), { params: new HttpParams(), responseType: 'text' }));
  }
}
