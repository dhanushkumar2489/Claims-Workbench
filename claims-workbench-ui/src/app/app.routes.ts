import { Routes } from '@angular/router';

// Each screen is lazy-loaded, so the first page only downloads its own code.
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  {
    path: 'dashboard',
    title: 'Dashboard · ProtectYou Claims',
    loadComponent: () => import('./features/dashboard/dashboard-page').then(m => m.DashboardPage)
  },
  {
    path: 'claims',
    title: 'Claims · ProtectYou Claims',
    loadComponent: () => import('./features/claims/claims-list-page').then(m => m.ClaimsListPage)
  },
  {
    // :id is passed to the component as an input (withComponentInputBinding in app.config.ts).
    path: 'claims/:id',
    title: 'Claim · ProtectYou Claims',
    loadComponent: () => import('./features/claims/claim-detail-page').then(m => m.ClaimDetailPage)
  },
  { path: '**', redirectTo: 'dashboard' }
];
