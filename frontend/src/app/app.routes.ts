import { Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';

/**
 * Application routes. `/loans` is the guarded default; `/login` is public.
 * Components are lazy-loaded to keep the initial bundle lean.
 */
export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () =>
      import('./pages/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'loans',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/loans/pages/loans-page/loans-page.component').then(
        (m) => m.LoansPageComponent,
      ),
  },
  { path: '', pathMatch: 'full', redirectTo: 'loans' },
  { path: '**', redirectTo: 'loans' },
];
