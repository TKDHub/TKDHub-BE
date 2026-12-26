export type RoleName = 'Root' | 'SuberAdmin' | 'Admin' | 'Coach' | 'Student';

export interface RoleInfo {
  id: number;
  name: RoleName;
  label: string;
  blurb: string;
  icon: string;
  tone: 'gold' | 'brand' | 'info' | 'ok' | 'warn';
}

/** The four roles of the platform. `SuberAdmin` is the spelling the API uses for the owner. */
export const ROLES: RoleInfo[] = [
  { id: 5, name: 'Root', label: 'Root', icon: 'star', tone: 'gold',
    blurb: 'Platform operator above every center: sees and manages all tenants, users, branches and error logs.' },
  { id: 1, name: 'SuberAdmin', label: 'Owner', icon: 'crown', tone: 'brand',
    blurb: 'Full control of their own center: every branch, users, billing settings, voids and the audit log.' },
  { id: 2, name: 'Admin', label: 'Manager', icon: 'shield', tone: 'info',
    blurb: 'Runs day-to-day work for the branches they belong to: students, classes, checkout and payments.' },
  { id: 3, name: 'Coach', label: 'Coach', icon: 'award', tone: 'ok',
    blurb: 'Teaches classes. Dojo access for coaches is on the roadmap.' },
  { id: 4, name: 'Student', label: 'Student', icon: 'user', tone: 'warn',
    blurb: 'A member account. No admin access.' },
];

export const roleByName = (name: string): RoleInfo | undefined => ROLES.find(r => r.name === name);
export const roleById = (id: number): RoleInfo | undefined => ROLES.find(r => r.id === id);

export interface Branch {
  id: string;
  tenantId: string;
  name: string;
  email: string;
  phoneNumber?: string | null;
  enabled: boolean;
  addressCountry?: string | null;
  addressState?: string | null;
  addressCity?: string | null;
  addressStreet?: string | null;
  timeZone?: string | null;
  currency?: string | null;
}

export interface Tenant {
  id: string;
  name: string;
  subdomain: string;
  contactEmail: string;
  status: number;
  subscriptionPlan: string;
  maxUsers: number;
  createdOn: string;
  branches: Branch[];
}

export interface UserProfile {
  id: string;
  tenantId: string;
  username: string;
  email: string;
  phoneNumber?: string | null;
  roles: string[];
  status: number; // 1 active · 2 inactive · 3 deleted
  emailConfirmed: boolean;
  failedLoginAttempts: number;
  lastLoginDate?: string | null;
  lockoutEnd?: string | null;
  createdOn: string;
  createdByName?: string;
  branches: Branch[];
}

export interface ErrorLog {
  id: string;
  message: string;
  stackTrace?: string | null;
  exceptionType?: string | null;
  statusCode?: number | null;
  requestPath?: string | null;
  requestMethod?: string | null;
  userId?: string | null;
  tenantId?: string | null;
  traceId?: string | null;
  severity?: string | null;
  timestamp: string;
  isResolved: boolean;
  resolutionNotes?: string | null;
  resolvedAt?: string | null;
}

export interface Paged<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface PagedRequest {
  page: number;
  pageSize: number;
  sortBy?: string;
  sortDescending?: boolean;
  filters?: { column: string; operator: number; value: string }[];
}

export interface Session {
  userId: string;
  username: string;
  email: string;
  roles: string[];
  tenant: { id: string; name: string; subdomain: string };
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
}
