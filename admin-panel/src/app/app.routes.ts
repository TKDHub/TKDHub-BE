import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards';
import { ShellComponent } from './layout/shell';

export const routes: Routes = [
  { path: 'login', canActivate: [guestGuard], loadComponent: () => import('./pages/login').then(m => m.LoginComponent), title: 'Sign in · TKDHub Admin' },
  { path: 'signup', canActivate: [guestGuard], loadComponent: () => import('./pages/signup').then(m => m.SignupComponent), title: 'Create your center · TKDHub Admin' },
  {
    path: '', component: ShellComponent, canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', loadComponent: () => import('./pages/dashboard').then(m => m.DashboardComponent), title: 'Dashboard · TKDHub Admin' },
      { path: 'users', loadComponent: () => import('./pages/users').then(m => m.UsersComponent), title: 'Users · TKDHub Admin' },
      { path: 'roles', loadComponent: () => import('./pages/roles').then(m => m.RolesComponent), title: 'Roles · TKDHub Admin' },
      { path: 'branches', loadComponent: () => import('./pages/branches').then(m => m.BranchesComponent), title: 'Branches · TKDHub Admin' },
      { path: 'tenants', loadComponent: () => import('./pages/tenants').then(m => m.TenantsComponent), title: 'Tenants · TKDHub Admin' },
      { path: 'logs', loadComponent: () => import('./pages/logs').then(m => m.LogsComponent), title: 'Error logs · TKDHub Admin' },
      { path: 'settings', loadComponent: () => import('./pages/settings').then(m => m.SettingsComponent), title: 'Settings · TKDHub Admin' },
    ],
  },
  { path: '**', redirectTo: '' },
];
