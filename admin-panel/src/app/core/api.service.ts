import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AuthService } from './auth.service';
import { ConnectionService } from './connection.service';
import { Branch, ErrorLog, Paged, PagedRequest, Tenant, UserProfile } from './models';

export interface NewUser {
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

  // ── Users ────────────────────────────────────────────────────────────────
  searchUsers(req: PagedRequest): Promise<Paged<UserProfile>> {
    return firstValueFrom(this.http.post<Paged<UserProfile>>(this.u('/api/User/search'), req));
  }

  getUser(id: string): Promise<UserProfile> {
    return firstValueFrom(this.http.get<UserProfile>(this.u(`/api/User/${id}`)));
  }

  createUser(u: NewUser): Promise<unknown> {
    return firstValueFrom(this.http.post(this.u('/api/Authentication/register'), {
      tenantId: this.tenantId, username: u.username, email: u.email, phoneNumber: u.phoneNumber,
      password: u.password, confirmPassword: u.password, roles: u.roles, branchIds: u.branchIds,
    }));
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

  createBranch(b: BranchInput): Promise<Branch> {
    return firstValueFrom(this.http.post<Branch>(this.u('/api/Branches'), { ...b, tenantId: this.tenantId }));
  }

  updateBranch(id: string, b: BranchInput): Promise<Branch> {
    return firstValueFrom(this.http.put<Branch>(this.u(`/api/Branches/${id}`), { ...b, branchId: id, tenantId: this.tenantId }));
  }

  deleteBranch(id: string): Promise<unknown> {
    return firstValueFrom(this.http.delete(this.u(`/api/Branches/${id}`)));
  }

  // ── Tenants ──────────────────────────────────────────────────────────────
  searchTenants(req: PagedRequest): Promise<Paged<Tenant>> {
    return firstValueFrom(this.http.post<Paged<Tenant>>(this.u('/api/Tenants/search'), req));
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
