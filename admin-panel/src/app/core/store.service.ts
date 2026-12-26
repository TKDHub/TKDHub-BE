import { Injectable, computed, inject, signal } from '@angular/core';
import { ApiService } from './api.service';
import { Branch, ErrorLog, Tenant, UserProfile } from './models';

/** Shared, lazily-loaded lists so the pages feel instant and agree with each other. */
@Injectable({ providedIn: 'root' })
export class StoreService {
  private readonly api = inject(ApiService);

  readonly users = signal<UserProfile[]>([]);
  readonly branches = signal<Branch[]>([]);
  readonly errorsOpen = signal<ErrorLog[]>([]);
  readonly tenants = signal<Tenant[]>([]);
  readonly loadedTenants = signal(false);
  readonly usersTotal = signal(0);
  readonly loadingUsers = signal(false);
  readonly loadingBranches = signal(false);
  readonly loadedUsers = signal(false);
  readonly loadedBranches = signal(false);

  readonly activeUsers = computed(() => this.users().filter(u => u.status === 1));
  readonly byRole = computed(() => {
    const out: Record<string, UserProfile[]> = { Root: [], SuberAdmin: [], Admin: [], Coach: [], Student: [] };
    for (const u of this.users()) for (const r of u.roles) (out[r] ??= []).push(u);
    return out;
  });

  async loadUsers(force = false): Promise<void> {
    if (this.loadingUsers() || (this.loadedUsers() && !force)) return;
    this.loadingUsers.set(true);
    try {
      const all: UserProfile[] = [];
      let page = 1, pages = 1;
      do {
        const r = await this.api.searchUsers({ page, pageSize: 100, sortBy: 'CreatedOn', sortDescending: true });
        all.push(...r.items);
        pages = r.totalPages || 1;
        this.usersTotal.set(r.totalCount);
        page++;
      } while (page <= pages && page <= 20);
      this.users.set(all);
      this.loadedUsers.set(true);
    } finally { this.loadingUsers.set(false); }
  }

  async loadBranches(force = false): Promise<void> {
    if (this.loadingBranches() || (this.loadedBranches() && !force)) return;
    this.loadingBranches.set(true);
    try {
      const all: Branch[] = [];
      let page = 1, pages = 1;
      do {
        const r = await this.api.searchBranches({ page, pageSize: 100, sortBy: 'Name' });
        all.push(...r.items);
        pages = r.totalPages || 1;
        page++;
      } while (page <= pages && page <= 10);
      this.branches.set(all);
      this.loadedBranches.set(true);
    } finally { this.loadingBranches.set(false); }
  }

  /** Every center (Root) — or just your own. */
  async loadTenants(force = false): Promise<void> {
    if (this.loadedTenants() && !force) return;
    const r = await this.api.searchTenants({ page: 1, pageSize: 100, sortBy: 'Name' });
    this.tenants.set(r.items);
    this.loadedTenants.set(true);
  }

  tenantName(id: string): string { return this.tenants().find(t => t.id === id)?.name ?? '—'; }

  patchUser(u: UserProfile): void { this.users.update(list => list.map(x => (x.id === u.id ? u : x))); }
  removeUser(id: string): void { this.users.update(list => list.filter(x => x.id !== id)); this.usersTotal.update(n => Math.max(0, n - 1)); }
  membersOf(branchId: string): UserProfile[] { return this.users().filter(u => u.branches?.some(b => b.id === branchId)); }
}
