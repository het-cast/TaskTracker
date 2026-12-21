import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'TaskTracker',
    // Lazy-loaded: the Home component is a separate JS chunk, downloaded only when this route is visited.
    loadComponent: () => import('./features/home/home').then((m) => m.Home),
  },
  // Unknown URLs go home for now; a proper "not found" page comes with the real features.
  { path: '**', redirectTo: '' },
];
